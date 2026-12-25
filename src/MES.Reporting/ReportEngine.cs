using System.Globalization;

namespace MES.Reporting;

/// <summary>
/// Runs a report specification over the rows of a dataset: filters, grouping and aggregates, sorting and the choice
/// of columns. It works on rows in memory and never builds SQL, so a report can only use what a dataset exposes.
/// </summary>
public static class ReportEngine
{
    public static ReportResult Execute(
        IReadOnlyList<ReportFieldInfo> fields,
        IReadOnlyList<IReadOnlyDictionary<string, object?>> rows,
        ReportSpecification specification,
        bool sourceWasTruncated,
        DateTimeOffset generatedAtUtc,
        int maximumRowsAllowed = ReportLimits.MaximumRows)
    {
        var fieldsByKey = fields.ToDictionary(field => field.Key, StringComparer.OrdinalIgnoreCase);
        Validate(fieldsByKey, specification);

        var maximumRows = Math.Clamp(specification.MaximumRows, 1, maximumRowsAllowed);
        var matchingRows = rows.Where(row => RowMatchesAllFilters(row, fieldsByKey, specification.Filters)).ToList();

        List<ReportColumn> outputColumns;
        List<List<object?>> outputRows;
        var isGrouped = specification.GroupBy.Count > 0 || specification.Aggregates.Count > 0;
        if (isGrouped)
        {
            (outputColumns, outputRows) = BuildGroupedRows(fieldsByKey, matchingRows, specification);
        }
        else
        {
            (outputColumns, outputRows) = BuildPlainRows(fields, fieldsByKey, matchingRows, specification);
        }

        var matchedRowCount = outputRows.Count;
        var isTruncated = sourceWasTruncated;
        if (outputRows.Count > maximumRows)
        {
            outputRows = outputRows.Take(maximumRows).ToList();
            isTruncated = true;
        }

        return new ReportResult(
            outputColumns,
            outputRows.Select(outputRow => (IReadOnlyList<object?>)outputRow).ToList(),
            matchedRowCount,
            isTruncated,
            generatedAtUtc);
    }

    // ---- validation ---------------------------------------------------------------------------

    public static void Validate(IReadOnlyDictionary<string, ReportFieldInfo> fieldsByKey, ReportSpecification specification)
    {
        foreach (var columnKey in specification.Columns)
        {
            RequireField(fieldsByKey, columnKey, "columns");
        }
        foreach (var groupKey in specification.GroupBy)
        {
            RequireField(fieldsByKey, groupKey, "groupBy");
        }
        foreach (var filter in specification.Filters)
        {
            var field = RequireField(fieldsByKey, filter.Field, "filters");
            ValidateFilter(field, filter);
        }
        foreach (var aggregate in specification.Aggregates)
        {
            if (aggregate.Function == ReportAggregateFunction.Count)
            {
                continue;
            }
            if (string.IsNullOrWhiteSpace(aggregate.Field))
            {
                throw new ReportSpecificationException("aggregates", $"{aggregate.Function} needs a field.");
            }
            var field = RequireField(fieldsByKey, aggregate.Field, "aggregates");
            var isNumeric = field.Type == ReportFieldType.Number;
            var isOrderable = field.Type is ReportFieldType.Number or ReportFieldType.Date;
            var allowed = aggregate.Function is ReportAggregateFunction.Sum or ReportAggregateFunction.Average
                ? isNumeric
                : isOrderable;
            if (!allowed)
            {
                throw new ReportSpecificationException(
                    "aggregates",
                    $"{aggregate.Function} cannot be used on '{field.Label}' ({field.Type}).");
            }
        }
        if (specification.Aggregates.Count > 0 && specification.GroupBy.Count == 0 && specification.Columns.Count > 0)
        {
            // Aggregates without groups give one total row; plain columns would have no meaning there.
            throw new ReportSpecificationException("columns", "Choose group fields or columns, not plain columns together with aggregates only.");
        }
    }

    private static ReportFieldInfo RequireField(IReadOnlyDictionary<string, ReportFieldInfo> fieldsByKey, string? key, string part)
    {
        if (string.IsNullOrWhiteSpace(key) || !fieldsByKey.TryGetValue(key, out var field))
        {
            throw new ReportSpecificationException(part, $"'{key}' is not a field of this dataset.");
        }
        return field;
    }

    private static void ValidateFilter(ReportFieldInfo field, ReportFilter filter)
    {
        var isTextOperator = filter.Operator is ReportFilterOperator.Contains or ReportFilterOperator.StartsWith;
        var isRangeOperator = filter.Operator is ReportFilterOperator.GreaterThan or ReportFilterOperator.GreaterThanOrEqual
            or ReportFilterOperator.LessThan or ReportFilterOperator.LessThanOrEqual;
        if (isTextOperator && field.Type != ReportFieldType.Text)
        {
            throw new ReportSpecificationException("filters", $"'{filter.Operator}' only fits text fields; '{field.Label}' is {field.Type}.");
        }
        if (isRangeOperator && field.Type is ReportFieldType.Text or ReportFieldType.Boolean)
        {
            throw new ReportSpecificationException("filters", $"'{filter.Operator}' only fits number and date fields; '{field.Label}' is {field.Type}.");
        }
        var needsValue = filter.Operator is not (ReportFilterOperator.IsEmpty or ReportFilterOperator.IsNotEmpty);
        if (!needsValue)
        {
            return;
        }
        if (string.IsNullOrEmpty(filter.Value))
        {
            throw new ReportSpecificationException("filters", $"The filter on '{field.Label}' needs a value.");
        }
        if (field.Type != ReportFieldType.Text && TryParseValue(field.Type, filter.Value) is null)
        {
            throw new ReportSpecificationException("filters", $"'{filter.Value}' is not a valid {field.Type} value for '{field.Label}'.");
        }
    }

    // ---- filtering ----------------------------------------------------------------------------

    private static bool RowMatchesAllFilters(
        IReadOnlyDictionary<string, object?> row,
        IReadOnlyDictionary<string, ReportFieldInfo> fieldsByKey,
        IReadOnlyList<ReportFilter> filters)
    {
        foreach (var filter in filters)
        {
            var field = fieldsByKey[filter.Field];
            row.TryGetValue(field.Key, out var cellValue);
            if (!CellMatchesFilter(cellValue, field, filter))
            {
                return false;
            }
        }
        return true;
    }

    private static bool CellMatchesFilter(object? cellValue, ReportFieldInfo field, ReportFilter filter)
    {
        var cellIsEmpty = cellValue is null || cellValue is string text && text.Length == 0;
        if (filter.Operator == ReportFilterOperator.IsEmpty)
        {
            return cellIsEmpty;
        }
        if (filter.Operator == ReportFilterOperator.IsNotEmpty)
        {
            return !cellIsEmpty;
        }
        if (cellIsEmpty)
        {
            return filter.Operator == ReportFilterOperator.NotEquals;
        }

        if (field.Type == ReportFieldType.Text)
        {
            var cellText = Convert.ToString(cellValue, CultureInfo.InvariantCulture) ?? "";
            var wanted = filter.Value ?? "";
            return filter.Operator switch
            {
                ReportFilterOperator.Equals => string.Equals(cellText, wanted, StringComparison.OrdinalIgnoreCase),
                ReportFilterOperator.NotEquals => !string.Equals(cellText, wanted, StringComparison.OrdinalIgnoreCase),
                ReportFilterOperator.Contains => cellText.Contains(wanted, StringComparison.OrdinalIgnoreCase),
                ReportFilterOperator.StartsWith => cellText.StartsWith(wanted, StringComparison.OrdinalIgnoreCase),
                _ => false,
            };
        }

        var wantedValue = TryParseValue(field.Type, filter.Value);
        if (wantedValue is null)
        {
            return false;
        }
        var comparison = CompareValues(cellValue, wantedValue);
        return filter.Operator switch
        {
            ReportFilterOperator.Equals => comparison == 0,
            ReportFilterOperator.NotEquals => comparison != 0,
            ReportFilterOperator.GreaterThan => comparison > 0,
            ReportFilterOperator.GreaterThanOrEqual => comparison >= 0,
            ReportFilterOperator.LessThan => comparison < 0,
            ReportFilterOperator.LessThanOrEqual => comparison <= 0,
            _ => false,
        };
    }

    private static object? TryParseValue(ReportFieldType type, string? valueText)
    {
        switch (type)
        {
            case ReportFieldType.Number:
                return decimal.TryParse(valueText, NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
                    ? number
                    : null;
            case ReportFieldType.Date:
                return DateTimeOffset.TryParse(
                    valueText,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var date)
                    ? date
                    : null;
            case ReportFieldType.Boolean:
                return bool.TryParse(valueText, out var flag) ? flag : null;
            default:
                return valueText;
        }
    }

    // ---- plain rows ---------------------------------------------------------------------------

    private static (List<ReportColumn>, List<List<object?>>) BuildPlainRows(
        IReadOnlyList<ReportFieldInfo> fields,
        IReadOnlyDictionary<string, ReportFieldInfo> fieldsByKey,
        List<IReadOnlyDictionary<string, object?>> matchingRows,
        ReportSpecification specification)
    {
        var chosenFields = specification.Columns.Count > 0
            ? specification.Columns.Select(columnKey => fieldsByKey[columnKey]).ToList()
            : fields.ToList();

        IEnumerable<IReadOnlyDictionary<string, object?>> orderedRows = matchingRows;
        if (!string.IsNullOrWhiteSpace(specification.SortField))
        {
            var sortField = RequireField(fieldsByKey, specification.SortField, "sortField");
            orderedRows = SortRows(matchingRows, row => row.GetValueOrDefault(sortField.Key), specification.SortDescending);
        }

        var outputRows = orderedRows
            .Select(row => chosenFields.Select(field => NormalizeCell(row.GetValueOrDefault(field.Key))).ToList())
            .ToList();
        var columns = chosenFields.Select(field => new ReportColumn(field.Key, field.Label, field.Type)).ToList();
        return (columns, outputRows);
    }

    // ---- grouped rows -------------------------------------------------------------------------

    private static (List<ReportColumn>, List<List<object?>>) BuildGroupedRows(
        IReadOnlyDictionary<string, ReportFieldInfo> fieldsByKey,
        List<IReadOnlyDictionary<string, object?>> matchingRows,
        ReportSpecification specification)
    {
        var groupFields = specification.GroupBy.Select(groupKey => fieldsByKey[groupKey]).ToList();
        var aggregates = specification.Aggregates.Count > 0
            ? specification.Aggregates
            : [new ReportAggregate(ReportAggregateFunction.Count, null)];

        var columns = new List<ReportColumn>();
        columns.AddRange(groupFields.Select(field => new ReportColumn(field.Key, field.Label, field.Type)));
        foreach (var aggregate in aggregates)
        {
            columns.Add(DescribeAggregateColumn(fieldsByKey, aggregate));
        }

        var groups = matchingRows
            .GroupBy(row => string.Join('\u001f', groupFields.Select(field => KeyOf(row.GetValueOrDefault(field.Key)))))
            .ToList();

        var outputRows = new List<List<object?>>();
        foreach (var group in groups)
        {
            var firstRow = group.First();
            var outputRow = new List<object?>();
            foreach (var field in groupFields)
            {
                outputRow.Add(NormalizeCell(firstRow.GetValueOrDefault(field.Key)));
            }
            foreach (var aggregate in aggregates)
            {
                outputRow.Add(Aggregate(group, aggregate));
            }
            outputRows.Add(outputRow);
        }

        var sortKey = specification.SortField;
        var sortColumnIndex = columns.FindIndex(column => string.Equals(column.Key, sortKey, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(sortKey) && sortColumnIndex < 0)
        {
            throw new ReportSpecificationException("sortField", $"'{sortKey}' is not a column of the grouped report.");
        }
        if (sortColumnIndex < 0 && groupFields.Count > 0)
        {
            sortColumnIndex = 0;
        }
        if (sortColumnIndex >= 0)
        {
            var descending = !string.IsNullOrWhiteSpace(sortKey) && specification.SortDescending;
            outputRows = SortRows(outputRows, row => row[sortColumnIndex], descending).ToList();
        }
        return (columns, outputRows);
    }

    public static string AggregateKey(ReportAggregate aggregate)
    {
        return aggregate.Function == ReportAggregateFunction.Count && string.IsNullOrWhiteSpace(aggregate.Field)
            ? "count"
            : $"{aggregate.Function.ToString().ToLowerInvariant()}_{aggregate.Field}";
    }

    private static ReportColumn DescribeAggregateColumn(
        IReadOnlyDictionary<string, ReportFieldInfo> fieldsByKey,
        ReportAggregate aggregate)
    {
        var key = AggregateKey(aggregate);
        if (aggregate.Function == ReportAggregateFunction.Count && string.IsNullOrWhiteSpace(aggregate.Field))
        {
            return new ReportColumn(key, "Count", ReportFieldType.Number);
        }
        var field = fieldsByKey[aggregate.Field!];
        var outputType = aggregate.Function is ReportAggregateFunction.Minimum or ReportAggregateFunction.Maximum
            ? field.Type
            : ReportFieldType.Number;
        return new ReportColumn(key, $"{aggregate.Function} of {field.Label}", outputType);
    }

    private static object? Aggregate(IEnumerable<IReadOnlyDictionary<string, object?>> groupRows, ReportAggregate aggregate)
    {
        if (aggregate.Function == ReportAggregateFunction.Count)
        {
            if (string.IsNullOrWhiteSpace(aggregate.Field))
            {
                return (decimal)groupRows.Count();
            }
            return (decimal)groupRows.Count(row => row.GetValueOrDefault(aggregate.Field) is not null);
        }

        var cellValues = groupRows
            .Select(row => row.GetValueOrDefault(aggregate.Field!))
            .Where(cellValue => cellValue is not null)
            .ToList();
        if (cellValues.Count == 0)
        {
            return null;
        }
        switch (aggregate.Function)
        {
            case ReportAggregateFunction.Sum:
                return Math.Round(cellValues.Sum(cellValue => Convert.ToDecimal(cellValue, CultureInfo.InvariantCulture)), 6);
            case ReportAggregateFunction.Average:
                return Math.Round(cellValues.Average(cellValue => Convert.ToDecimal(cellValue, CultureInfo.InvariantCulture)), 6);
            case ReportAggregateFunction.Minimum:
                return cellValues.Aggregate((smallest, candidate) => CompareValues(candidate, smallest) < 0 ? candidate : smallest);
            default:
                return cellValues.Aggregate((largest, candidate) => CompareValues(candidate, largest) > 0 ? candidate : largest);
        }
    }

    // ---- helpers ------------------------------------------------------------------------------

    private static string KeyOf(object? cellValue)
    {
        return cellValue switch
        {
            null => "\u0000",
            DateTimeOffset date => date.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => cellValue.ToString() ?? "",
        };
    }

    /// <summary>Keeps cell values to text, number (decimal), date (DateTimeOffset), true/false and null.</summary>
    private static object? NormalizeCell(object? cellValue)
    {
        return cellValue switch
        {
            null => null,
            string or decimal or bool or DateTimeOffset => cellValue,
            DateOnly dateOnly => new DateTimeOffset(dateOnly.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            int or long or short or byte => Convert.ToDecimal(cellValue, CultureInfo.InvariantCulture),
            double or float => Convert.ToDecimal(cellValue, CultureInfo.InvariantCulture),
            _ => cellValue.ToString(),
        };
    }

    private static IEnumerable<TRow> SortRows<TRow>(IEnumerable<TRow> rows, Func<TRow, object?> selectKey, bool descending)
    {
        var withKeys = rows.Select(row => (Row: row, Key: selectKey(row))).ToList();
        var present = withKeys.Where(item => item.Key is not null).ToList();
        var missing = withKeys.Where(item => item.Key is null).Select(item => item.Row);
        var comparer = Comparer<object?>.Create(CompareValues);
        var sorted = descending
            ? present.OrderByDescending(item => item.Key, comparer)
            : present.OrderBy(item => item.Key, comparer);
        // Empty values always come last, in either direction.
        return sorted.Select(item => item.Row).Concat(missing);
    }

    public static int CompareValues(object? left, object? right)
    {
        if (left is null || right is null)
        {
            return left is null ? (right is null ? 0 : -1) : 1;
        }
        if (IsNumeric(left) && IsNumeric(right))
        {
            return Convert.ToDecimal(left, CultureInfo.InvariantCulture)
                .CompareTo(Convert.ToDecimal(right, CultureInfo.InvariantCulture));
        }
        if (left is DateTimeOffset leftDate && right is DateTimeOffset rightDate)
        {
            return leftDate.CompareTo(rightDate);
        }
        if (left is bool leftFlag && right is bool rightFlag)
        {
            return leftFlag.CompareTo(rightFlag);
        }
        return string.Compare(
            Convert.ToString(left, CultureInfo.InvariantCulture),
            Convert.ToString(right, CultureInfo.InvariantCulture),
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsNumeric(object value) => value is decimal or int or long or short or byte or double or float;
}
