const test = require('node:test');
const assert = require('node:assert/strict');
const path = require('node:path');

const scriptsFolder = path.join(__dirname, '..', '..', 'src', 'MES.Web', 'wwwroot', 'js');
const scanInput = require(path.join(scriptsFolder, 'mes-scan-input.js'));
const keyboardGuard = require(path.join(scriptsFolder, 'mes-keyboard-guard.js'));
const numericInput = require(path.join(scriptsFolder, 'mes-numeric-input.js'));
const resizableTable = require(path.join(scriptsFolder, 'mes-resizable-table.js'));
const idleWarning = require(path.join(scriptsFolder, 'mes-idle-warning.js'));
const tableExport = require(path.join(scriptsFolder, 'mes-table-export.js'));
const keypad = require(path.join(scriptsFolder, 'mes-keypad.js'));

test('scan detection: fast keystrokes are a scan, human typing is not', () => {
    assert.equal(scanInput.looksLikeScan([0, 10, 20, 30, 40, 50]), true);
    assert.equal(scanInput.looksLikeScan([0, 200, 400, 600, 800]), false);
    assert.equal(scanInput.looksLikeScan([0, 10, 20]), false, 'too short');
    assert.equal(scanInput.looksLikeScan(undefined), false);
});

test('scan affixes are removed only when present', () => {
    assert.equal(scanInput.stripScanAffixes('~LOT-1#', '~', '#'), 'LOT-1');
    assert.equal(scanInput.stripScanAffixes('LOT-1', '~', '#'), 'LOT-1');
    assert.equal(scanInput.stripScanAffixes('~LOT-1', '~', null), 'LOT-1');
    assert.equal(scanInput.stripScanAffixes(null, '~', '#'), '');
});

test('next field skips unusable ones and reports the end', () => {
    assert.equal(scanInput.indexOfNextField([true, false, true], 0), 2);
    assert.equal(scanInput.indexOfNextField([true, true], 1), -1);
    assert.equal(scanInput.indexOfNextField([true, true], -1), 0);
});

test('kiosk guard blocks navigation keys outside fields only', () => {
    assert.equal(keyboardGuard.isNavigationKeyBlocked({ key: 'Backspace', altKey: false }, false), true);
    assert.equal(keyboardGuard.isNavigationKeyBlocked({ key: 'Backspace', altKey: false }, true), false);
    assert.equal(keyboardGuard.isNavigationKeyBlocked({ key: 'ArrowLeft', altKey: true }, true), true);
    assert.equal(keyboardGuard.isNavigationKeyBlocked({ key: 'ArrowLeft', altKey: false }, false), false);
    assert.equal(keyboardGuard.isEditableTarget('INPUT', 'text', false), true);
    assert.equal(keyboardGuard.isEditableTarget('INPUT', 'checkbox', false), false);
    assert.equal(keyboardGuard.isEditableTarget('DIV', undefined, true), true);
    assert.equal(keyboardGuard.isSearchShortcut({ key: '/' }, false), true);
    assert.equal(keyboardGuard.isSearchShortcut({ key: '/' }, true), false);
});

test('numeric text is cleaned according to the options', () => {
    assert.equal(numericInput.sanitizeNumericText('12ab3', {}), '123');
    assert.equal(numericInput.sanitizeNumericText('1,25', { decimals: 2 }), '1.25');
    assert.equal(numericInput.sanitizeNumericText('1.2.3', { decimals: 2 }), '1.23');
    assert.equal(numericInput.sanitizeNumericText('1.239', { decimals: 2 }), '1.23');
    assert.equal(numericInput.sanitizeNumericText('-5', { allowNegative: true }), '-5');
    assert.equal(numericInput.sanitizeNumericText('-5', {}), '5');
    assert.equal(numericInput.sanitizeNumericText('7.5', { decimals: 0 }), '75');
});

test('numeric range messages', () => {
    assert.equal(numericInput.validateNumericRange('5', 1, 10), null);
    assert.equal(numericInput.validateNumericRange('', 1, 10), null);
    assert.equal(numericInput.validateNumericRange('0', 1, 10), 'Enter a value from 1 to 10.');
    assert.equal(numericInput.validateNumericRange('0', 1, null), 'Enter a value of at least 1.');
    assert.equal(numericInput.validateNumericRange('11', null, 10), 'Enter a value of at most 10.');
    assert.equal(numericInput.validateNumericRange('abc', null, null), 'Enter a number.');
});

test('column widths: clamp, save and restore, ignore damaged storage', () => {
    assert.equal(resizableTable.clampColumnWidth(10), 40);
    assert.equal(resizableTable.clampColumnWidth(120.4), 120);
    assert.equal(resizableTable.clampColumnWidth(NaN), 40);
    const stored = resizableTable.serializeColumnWidths([100.2, NaN, 50]);
    assert.deepEqual(resizableTable.parseColumnWidths(stored), [100, null, 50]);
    assert.deepEqual(resizableTable.parseColumnWidths('not json'), []);
    assert.deepEqual(resizableTable.parseColumnWidths('{"a":1}'), []);
    assert.deepEqual(resizableTable.parseColumnWidths(null), []);
});

test('idle state moves from active to warning to expired', () => {
    const timeout = 10 * 60 * 1000;
    const warning = 60 * 1000;
    assert.equal(idleWarning.computeIdleState(1000, 0, timeout, warning).state, 'active');
    const inWarning = idleWarning.computeIdleState(timeout - 30000, 0, timeout, warning);
    assert.equal(inWarning.state, 'warning');
    assert.equal(inWarning.secondsLeft, 30);
    assert.equal(idleWarning.computeIdleState(timeout, 0, timeout, warning).state, 'expired');
    assert.equal(idleWarning.formatCountdown(65), '1:05');
    assert.equal(idleWarning.formatCountdown(-3), '0:00');
});

test('csv export quotes cells and neutralises formulas', () => {
    assert.equal(tableExport.escapeCsvCell('a,b'), '"a,b"');
    assert.equal(tableExport.escapeCsvCell('say "hi"'), '"say ""hi"""');
    assert.equal(tableExport.escapeCsvCell('=SUM(A1)'), "'=SUM(A1)");
    assert.equal(tableExport.escapeCsvCell('-12.5'), '-12.5');
    assert.equal(tableExport.escapeCsvCell(null), '');
    assert.equal(tableExport.rowsToCsv([['Lot', 'Qty'], ['L-1', '5']]), 'Lot,Qty\r\nL-1,5');
    assert.equal(tableExport.rowsToTabSeparatedText([['a\tb', 'c']]), 'a b\tc');
});

test('keypad keys build a valid number', () => {
    const options = { decimals: 2, allowNegative: true };
    let text = '';
    for (const key of ['1', '2', '.', '5', '0', '9']) {
        text = keypad.applyKeypadKey(text, key, options);
    }
    assert.equal(text, '12.50', 'third decimal digit is refused');
    assert.equal(keypad.applyKeypadKey(text, '.', options), '12.50', 'second point is refused');
    assert.equal(keypad.applyKeypadKey('', '.', options), '0.');
    assert.equal(keypad.applyKeypadKey('5', '-', options), '-5');
    assert.equal(keypad.applyKeypadKey('-5', '-', options), '5');
    assert.equal(keypad.applyKeypadKey('5', '-', {}), '5');
    assert.equal(keypad.applyKeypadKey('5', '.', { decimals: 0 }), '5');
    assert.equal(keypad.applyKeypadKey('123', 'Backspace', options), '12');
    assert.equal(keypad.applyKeypadKey('123', 'Clear', options), '');
});

test('excel export: a workbook is a valid zip with one worksheet per table and numbers kept numeric', () => {
    const workbookBytes = tableExport.buildWorkbookBytes([
        { name: 'Units', rows: [['Code', 'Qty'], ['KG', '12.5'], ['=SUM(A1)', 'x & y']] },
        { name: 'Units', rows: [['Only heading']] },
    ]);
    const view = new DataView(workbookBytes.buffer, workbookBytes.byteOffset, workbookBytes.byteLength);
    assert.equal(view.getUint32(0, true), 0x04034b50, 'starts with a zip local header');
    const endRecordOffset = workbookBytes.length - 22;
    assert.equal(view.getUint32(endRecordOffset, true), 0x06054b50, 'ends with the zip end record');
    const entryCount = view.getUint16(endRecordOffset + 10, true);
    assert.equal(entryCount, 7, 'content types, rels, workbook, workbook rels, styles and two sheets');

    const text = Buffer.from(workbookBytes).toString('utf8');
    assert.match(text, /<sheet name="Units" sheetId="1"/);
    assert.match(text, /<sheet name="Units \(2\)" sheetId="2"/, 'duplicate sheet names are made unique');
    assert.match(text, /<c r="B2"><v>12.5<\/v><\/c>/, 'plain numbers are numeric cells');
    assert.match(text, /t="inlineStr"><is><t xml:space="preserve">=SUM\(A1\)<\/t>/, 'a formula-looking cell stays text');
    assert.match(text, /x &amp; y/, 'text is escaped');
});

test('excel export: crc32 and column letters', () => {
    assert.equal(tableExport.crc32(new TextEncoder().encode('123456789')), 0xCBF43926);
    assert.equal(tableExport.columnLetters(0), 'A');
    assert.equal(tableExport.columnLetters(25), 'Z');
    assert.equal(tableExport.columnLetters(26), 'AA');
    assert.equal(tableExport.isPlainNumber('-3.25'), true);
    assert.equal(tableExport.isPlainNumber('007x'), false);
});
