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

    const api = { escapeCsvCell, rowsToCsv, rowsToTabSeparatedText, install };
    root.mesPortal = Object.assign(root.mesPortal || {}, { tableExport: api });
    if (typeof module !== 'undefined') { module.exports = api; }
})(typeof window !== 'undefined' ? window : globalThis);
