// Drag-to-resize columns for data tables, remembered per table in the browser.
//
//   <table data-mes-resizable="production-orders"> ... </table>
//
// The attribute value is the key under which widths are stored, so give each table its own name.
(function (root) {
    'use strict';

    const MINIMUM_COLUMN_WIDTH_PIXELS = 40;
    const STORAGE_PREFIX = 'mes.columnWidths.';

    function clampColumnWidth(requestedWidth, minimumWidth) {
        const smallestAllowed = minimumWidth ?? MINIMUM_COLUMN_WIDTH_PIXELS;
        if (!Number.isFinite(requestedWidth)) {
            return smallestAllowed;
        }
        return Math.max(smallestAllowed, Math.round(requestedWidth));
    }

    function serializeColumnWidths(widths) {
        return JSON.stringify(widths.map((width) => (Number.isFinite(width) ? Math.round(width) : null)));
    }

    /** Returns an array of widths, or an empty array when the stored text is missing or damaged. */
    function parseColumnWidths(storedText) {
        if (!storedText) {
            return [];
        }
        try {
            const parsed = JSON.parse(storedText);
            return Array.isArray(parsed)
                ? parsed.map((width) => (typeof width === 'number' && width > 0 ? width : null))
                : [];
        } catch {
            return [];
        }
    }

    function readStoredWidths(storageKey) {
        try {
            return parseColumnWidths(window.localStorage.getItem(STORAGE_PREFIX + storageKey));
        } catch {
            return [];
        }
    }

    function writeStoredWidths(storageKey, widths) {
        try {
            window.localStorage.setItem(STORAGE_PREFIX + storageKey, serializeColumnWidths(widths));
        } catch {
            // Storage can be blocked (private mode); resizing still works for this visit.
        }
    }

    function headerCellsOf(table) {
        return Array.from(table.querySelectorAll('thead th'));
    }

    function currentWidthsOf(table) {
        return headerCellsOf(table).map((headerCell) => headerCell.getBoundingClientRect().width);
    }

    function addResizeHandle(table, headerCell, columnIndex) {
        const handle = document.createElement('span');
        handle.className = 'mes-column-resize-handle';
        handle.setAttribute('aria-hidden', 'true');
        handle.addEventListener('pointerdown', (downEvent) => {
            downEvent.preventDefault();
            handle.setPointerCapture(downEvent.pointerId);
            const startX = downEvent.clientX;
            const startWidth = headerCell.getBoundingClientRect().width;
            const onMove = (moveEvent) => {
                headerCell.style.width = clampColumnWidth(startWidth + moveEvent.clientX - startX) + 'px';
            };
            const onUp = () => {
                handle.removeEventListener('pointermove', onMove);
                handle.removeEventListener('pointerup', onUp);
                writeStoredWidths(table.getAttribute('data-mes-resizable'), currentWidthsOf(table));
            };
            handle.addEventListener('pointermove', onMove);
            handle.addEventListener('pointerup', onUp);
        });
        headerCell.style.position = 'relative';
        headerCell.appendChild(handle);
    }

    function prepareTable(table) {
        if (table.dataset.mesResizablePrepared === 'true') {
            return;
        }
        const headerCells = headerCellsOf(table);
        if (headerCells.length === 0) {
            return;
        }
        table.dataset.mesResizablePrepared = 'true';
        const storedWidths = readStoredWidths(table.getAttribute('data-mes-resizable'));
        headerCells.forEach((headerCell, columnIndex) => {
            if (storedWidths[columnIndex]) {
                headerCell.style.width = clampColumnWidth(storedWidths[columnIndex]) + 'px';
            }
            addResizeHandle(table, headerCell, columnIndex);
        });
    }

    function prepareAllTables() {
        document.querySelectorAll('table[data-mes-resizable]').forEach(prepareTable);
    }

    function install() {
        // Blazor adds tables after load and after every navigation, so keep watching for new ones.
        new MutationObserver(prepareAllTables).observe(document.body, { childList: true, subtree: true });
        prepareAllTables();
    }

    const api = { clampColumnWidth, serializeColumnWidths, parseColumnWidths, install };
    root.mesPortal = Object.assign(root.mesPortal || {}, { resizableTable: api });
    if (typeof module !== 'undefined') { module.exports = api; }
})(typeof window !== 'undefined' ? window : globalThis);
