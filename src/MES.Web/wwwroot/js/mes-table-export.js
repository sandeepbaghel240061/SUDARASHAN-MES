// Copy or download any table as CSV.
//
//   <table data-mes-export="production-orders"> ... </table>
//
// A small "Copy" and "CSV" toolbar appears above the table. The CSV opens correctly in Excel (UTF-8 marker) and
// guards against spreadsheet formula injection: cells starting with = + - @ are prefixed with an apostrophe.
(function (root) {
    'use strict';

    function neutraliseFormula(cellText) {
        // A plain negative number such as -12.5 is data, not a formula.
        const isPlainNumber = /^[-+]?\d+([.,]\d+)?$/.test(cellText);
        return !isPlainNumber && /^[=+\-@\t\r]/.test(cellText) ? "'" + cellText : cellText;
    }

    function escapeCsvCell(cellText) {
        const safeText = neutraliseFormula(String(cellText ?? ''));
        return /[",\r\n]/.test(safeText) ? '"' + safeText.replace(/"/g, '""') + '"' : safeText;
    }

    /** @param {string[][]} rows */
    function rowsToCsv(rows) {
        return rows.map((row) => row.map(escapeCsvCell).join(',')).join('\r\n');
    }

    function rowsToTabSeparatedText(rows) {
        return rows.map((row) => row.map((cell) => String(cell ?? '').replace(/[\t\r\n]+/g, ' ')).join('\t')).join('\n');
    }

    function readTableRows(table) {
        return Array.from(table.querySelectorAll('tr')).map((tableRow) =>
            Array.from(tableRow.querySelectorAll('th, td')).map((cell) => cell.innerText.trim()));
    }

    function downloadCsv(table, fileName) {
        const csvText = '\ufeff' + rowsToCsv(readTableRows(table));
        if (typeof window.mesDownload === 'function') {
            window.mesDownload(fileName + '.csv', 'text/csv;charset=utf-8', csvText);
        }
    }

    async function copyTable(table) {
        await navigator.clipboard.writeText(rowsToTabSeparatedText(readTableRows(table)));
    }


    // ---- Excel (.xlsx) -------------------------------------------------------------------------------------------
    // A workbook is a zip of a few XML files. The zip is written without compression ("stored"), which Excel accepts,
    // so no library is needed and the export works offline.

    const crcTable = (function buildCrcTable() {
        const table = new Uint32Array(256);
        for (let tableIndex = 0; tableIndex < 256; tableIndex++) {
            let crcValue = tableIndex;
            for (let bitIndex = 0; bitIndex < 8; bitIndex++) {
                crcValue = (crcValue & 1) ? (0xEDB88320 ^ (crcValue >>> 1)) : (crcValue >>> 1);
            }
            table[tableIndex] = crcValue >>> 0;
        }
        return table;
    })();

    function crc32(bytes) {
        let crcValue = 0xFFFFFFFF;
        for (let byteIndex = 0; byteIndex < bytes.length; byteIndex++) {
            crcValue = crcTable[(crcValue ^ bytes[byteIndex]) & 0xFF] ^ (crcValue >>> 8);
        }
        return (crcValue ^ 0xFFFFFFFF) >>> 0;
    }

    function escapeXml(text) {
        return String(text ?? '')
            .replace(/[\u0000-\u0008\u000B\u000C\u000E-\u001F]/g, '')
            .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }

    function columnLetters(zeroBasedIndex) {
        let letters = '';
        let remaining = zeroBasedIndex + 1;
        while (remaining > 0) {
            const remainder = (remaining - 1) % 26;
            letters = String.fromCharCode(65 + remainder) + letters;
            remaining = Math.floor((remaining - 1) / 26);
        }
        return letters;
    }

    /** Plain numbers become numeric cells (so Excel can sum them); everything else stays text and is never a formula. */
    function isPlainNumber(cellText) {
        return /^-?(0|[1-9]\d{0,14})(\.\d{1,10})?$/.test(cellText);
    }

    function buildSheetXml(rows) {
        const columnCount = rows.reduce((widest, row) => Math.max(widest, row.length), 1);
        const widths = [];
        for (let columnIndex = 0; columnIndex < columnCount; columnIndex++) {
            const longest = rows.slice(0, 200).reduce(
                (length, row) => Math.max(length, String(row[columnIndex] ?? '').length), 8);
            widths.push(Math.min(60, longest + 2));
        }
        const columnsXml = '<cols>' + widths.map((width, columnIndex) =>
            '<col min="' + (columnIndex + 1) + '" max="' + (columnIndex + 1) + '" width="' + width + '" customWidth="1"/>').join('') + '</cols>';
        const rowsXml = rows.map((row, rowIndex) => {
            const cellsXml = row.map((cellValue, columnIndex) => {
                const cellText = String(cellValue ?? '');
                const reference = columnLetters(columnIndex) + (rowIndex + 1);
                const styleAttribute = rowIndex === 0 ? ' s="1"' : '';
                if (cellText === '') {
                    return '';
                }
                if (rowIndex > 0 && isPlainNumber(cellText)) {
                    return '<c r="' + reference + '"><v>' + cellText + '</v></c>';
                }
                return '<c r="' + reference + '"' + styleAttribute + ' t="inlineStr"><is><t xml:space="preserve">' + escapeXml(cellText) + '</t></is></c>';
            }).join('');
            return '<row r="' + (rowIndex + 1) + '">' + cellsXml + '</row>';
        }).join('');
        const lastReference = columnLetters(columnCount - 1) + Math.max(1, rows.length);
        return '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            + '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
            + '<sheetViews><sheetView workbookViewId="0"><pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews>'
            + columnsXml + '<sheetData>' + rowsXml + '</sheetData>'
            + '<autoFilter ref="A1:' + lastReference + '"/></worksheet>';
    }

    function uniqueSheetName(requestedName, usedNames) {
        const cleaned = String(requestedName || 'Sheet').replace(/[\[\]:*?\/\\]/g, ' ').trim().slice(0, 31) || 'Sheet';
        let candidate = cleaned;
        let counter = 2;
        while (usedNames.has(candidate.toLowerCase())) {
            const suffix = ' (' + counter + ')';
            candidate = cleaned.slice(0, 31 - suffix.length) + suffix;
            counter++;
        }
        usedNames.add(candidate.toLowerCase());
        return candidate;
    }

    function zipStored(files) {
        const encoder = new TextEncoder();
        const localParts = [];
        const centralParts = [];
        let offset = 0;
        files.forEach((file) => {
            const nameBytes = encoder.encode(file.name);
            const dataBytes = encoder.encode(file.content);
            const checksum = crc32(dataBytes);
            const localHeader = new DataView(new ArrayBuffer(30));
            localHeader.setUint32(0, 0x04034b50, true);
            localHeader.setUint16(4, 20, true);
            localHeader.setUint16(6, 0x0800, true);
            localHeader.setUint32(14, checksum, true);
            localHeader.setUint32(18, dataBytes.length, true);
            localHeader.setUint32(22, dataBytes.length, true);
            localHeader.setUint16(26, nameBytes.length, true);
            localParts.push(new Uint8Array(localHeader.buffer), nameBytes, dataBytes);
            const centralHeader = new DataView(new ArrayBuffer(46));
            centralHeader.setUint32(0, 0x02014b50, true);
            centralHeader.setUint16(4, 20, true);
            centralHeader.setUint16(6, 20, true);
            centralHeader.setUint16(8, 0x0800, true);
            centralHeader.setUint32(16, checksum, true);
            centralHeader.setUint32(20, dataBytes.length, true);
            centralHeader.setUint32(24, dataBytes.length, true);
            centralHeader.setUint16(28, nameBytes.length, true);
            centralHeader.setUint32(42, offset, true);
            centralParts.push(new Uint8Array(centralHeader.buffer), nameBytes);
            offset += 30 + nameBytes.length + dataBytes.length;
        });
        const centralSize = centralParts.reduce((total, part) => total + part.length, 0);
        const endRecord = new DataView(new ArrayBuffer(22));
        endRecord.setUint32(0, 0x06054b50, true);
        endRecord.setUint16(8, files.length, true);
        endRecord.setUint16(10, files.length, true);
        endRecord.setUint32(12, centralSize, true);
        endRecord.setUint32(16, offset, true);
        const allParts = localParts.concat(centralParts, [new Uint8Array(endRecord.buffer)]);
        const result = new Uint8Array(allParts.reduce((total, part) => total + part.length, 0));
        let writePosition = 0;
        allParts.forEach((part) => { result.set(part, writePosition); writePosition += part.length; });
        return result;
    }

    /** @param {{name: string, rows: string[][]}[]} sheets  The first row of each sheet is its heading row. */
    function buildWorkbookBytes(sheets) {
        const usedNames = new Set();
        const namedSheets = sheets.map((sheet) => ({ name: uniqueSheetName(sheet.name, usedNames), rows: sheet.rows }));
        const files = [
            {
                name: '[Content_Types].xml',
                content: '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
                    + '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/>'
                    + '<Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>'
                    + '<Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>'
                    + namedSheets.map((sheet, sheetIndex) => '<Override PartName="/xl/worksheets/sheet' + (sheetIndex + 1)
                        + '.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>').join('')
                    + '</Types>',
            },
            {
                name: '_rels/.rels',
                content: '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
                    + '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>',
            },
            {
                name: 'xl/workbook.xml',
                content: '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" '
                    + 'xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets>'
                    + namedSheets.map((sheet, sheetIndex) => '<sheet name="' + escapeXml(sheet.name) + '" sheetId="' + (sheetIndex + 1)
                        + '" r:id="rId' + (sheetIndex + 1) + '"/>').join('') + '</sheets></workbook>',
            },
            {
                name: 'xl/_rels/workbook.xml.rels',
                content: '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
                    + namedSheets.map((sheet, sheetIndex) => '<Relationship Id="rId' + (sheetIndex + 1)
                        + '" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet' + (sheetIndex + 1) + '.xml"/>').join('')
                    + '<Relationship Id="rId' + (namedSheets.length + 1)
                    + '" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>',
            },
            {
                name: 'xl/styles.xml',
                content: '<?xml version="1.0" encoding="UTF-8" standalone="yes"?><styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
                    + '<fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts>'
                    + '<fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill>'
                    + '<fill><patternFill patternType="solid"><fgColor rgb="FFE7EEF7"/></patternFill></fill></fills>'
                    + '<borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>'
                    + '<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>'
                    + '<cellXfs count="2"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>'
                    + '<xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1"/></cellXfs>'
                    + '<cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles></styleSheet>',
            },
        ];
        namedSheets.forEach((sheet, sheetIndex) => {
            files.push({ name: 'xl/worksheets/sheet' + (sheetIndex + 1) + '.xml', content: buildSheetXml(sheet.rows) });
        });
        return zipStored(files);
    }

    // ---- Reading the tables of the page -------------------------------------------------------------------------

    /** Drops columns that are empty in every row (the icon-button columns of a list). */
    function dropEmptyColumns(rows) {
        const columnCount = rows.reduce((widest, row) => Math.max(widest, row.length), 0);
        const keptColumns = [];
        for (let columnIndex = 0; columnIndex < columnCount; columnIndex++) {
            if (rows.some((row) => String(row[columnIndex] ?? '').trim() !== '')) {
                keptColumns.push(columnIndex);
            }
        }
        return rows.map((row) => keptColumns.map((columnIndex) => row[columnIndex] ?? ''));
    }

    function nearestHeadingText(table) {
        const headings = Array.from(document.querySelectorAll('h1, h2, h3, h4, h5, h6, .mud-typography-h5, .mud-typography-h6'));
        let nearest = '';
        headings.forEach((heading) => {
            if (heading.compareDocumentPosition(table) & 4 /* table follows heading */) {
                nearest = heading.innerText.trim();
            }
        });
        return nearest;
    }

    function isExportableTable(table) {
        if (table.getAttribute('data-mes-export') === 'off' || table.closest('table') !== table) {
            return false;
        }
        if (table.parentElement && table.parentElement.closest('table')) {
            return false;
        }
        const rowCount = table.querySelectorAll('tr').length;
        return rowCount >= 2 && table.getClientRects().length > 0;
    }

    function findExportableTables() {
        const scope = document.querySelector('.mud-main-content') || document.body;
        return Array.from(scope.querySelectorAll('table')).filter(isExportableTable);
    }

    /** One sheet per table on the page, exactly as filtered and paged on screen. */
    function collectPageSheets() {
        return findExportableTables().map((table, tableIndex) => ({
            name: table.getAttribute('data-mes-export') || nearestHeadingText(table) || 'Table ' + (tableIndex + 1),
            rows: dropEmptyColumns(readTableRows(table)),
        })).filter((sheet) => sheet.rows.length > 1);
    }

    function downloadBytes(fileName, contentType, bytes) {
        const blob = new Blob([bytes], { type: contentType });
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(url);
    }

    /** Called by the Export button in the page header. Returns how many tables were exported (0 = nothing to export). */
    function exportPageToExcel(fileName) {
        const sheets = collectPageSheets();
        if (sheets.length === 0) {
            return 0;
        }
        const stamp = new Date().toISOString().slice(0, 16).replace(/[-:T]/g, '');
        downloadBytes((fileName || 'export') + '-' + stamp + '.xlsx',
            'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet', buildWorkbookBytes(sheets));
        return sheets.length;
    }

    /** CSV of the tables on the page (one block per table, a blank line between them). Returns how many tables. */
    function exportPageToCsv(fileName) {
        const sheets = collectPageSheets();
        if (sheets.length === 0) {
            return 0;
        }
        const stamp = new Date().toISOString().slice(0, 16).replace(/[-:T]/g, '');
        const blocks = sheets.map((sheet) => (sheets.length > 1 ? sheet.name + '\r\n' : '') + rowsToCsv(sheet.rows));
        downloadBytes((fileName || 'export') + '-' + stamp + '.csv', 'text/csv;charset=utf-8',
            new TextEncoder().encode('\ufeff' + blocks.join('\r\n\r\n')));
        return sheets.length;
    }

    /** Saves a file that the server streams to the browser (a DotNetStreamReference), for example a full list export. */
    async function downloadStream(fileName, contentType, streamReference) {
        const buffer = await streamReference.arrayBuffer();
        downloadBytes(fileName, contentType, new Uint8Array(buffer));
    }

    function addToolbar(table) {
        if (table.dataset.mesExportPrepared === 'true') {
            return;
        }
        table.dataset.mesExportPrepared = 'true';
        const fileName = table.getAttribute('data-mes-export') || 'table';
        const toolbar = document.createElement('div');
        toolbar.className = 'mes-table-toolbar';
        const copyButton = document.createElement('button');
        copyButton.type = 'button';
        copyButton.textContent = 'Copy';
        copyButton.addEventListener('click', async () => {
            await copyTable(table);
            copyButton.textContent = 'Copied';
            window.setTimeout(() => { copyButton.textContent = 'Copy'; }, 1500);
        });
        const csvButton = document.createElement('button');
        csvButton.type = 'button';
        csvButton.textContent = 'CSV';
        csvButton.addEventListener('click', () => downloadCsv(table, fileName));
        toolbar.append(copyButton, csvButton);
        table.parentNode.insertBefore(toolbar, table);
    }

    function addToolbarsToAllTables() {
        document.querySelectorAll('table[data-mes-export]').forEach(addToolbar);
    }

    function install() {
        new MutationObserver(addToolbarsToAllTables).observe(document.body, { childList: true, subtree: true });
        addToolbarsToAllTables();
    }

    const api = {
        escapeCsvCell, rowsToCsv, rowsToTabSeparatedText, install,
        buildWorkbookBytes, exportPageToExcel, exportPageToCsv, downloadStream, crc32, columnLetters, isPlainNumber,
    };
    root.mesPortal = Object.assign(root.mesPortal || {}, { tableExport: api });
    if (typeof module !== 'undefined') { module.exports = api; }
})(typeof window !== 'undefined' ? window : globalThis);
