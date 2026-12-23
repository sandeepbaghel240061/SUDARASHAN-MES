// Barcode scanner and Enter-key handling for shopfloor screens.
//
// A hardware scanner types like a very fast keyboard and ends with Enter. This module recognises that pattern, removes
// optional prefix/suffix characters, and moves focus to the next field so an operator can scan lot, order and
// machine codes one after another without touching the mouse.
//
// Markup (all optional):
//   <div data-mes-autoadvance-group>            fields inside are visited in order when Enter is pressed
//     <input data-mes-scan data-mes-scan-prefix="~" data-mes-scan-suffix="#" />
//     <input data-mes-autoadvance-when-full maxlength="6" />
//     <button data-mes-submit>Save</button>      clicked when Enter is pressed in the last field
//   </div>
(function (root) {
    'use strict';

    const DEFAULT_MAXIMUM_MILLISECONDS_BETWEEN_KEYS = 50;
    const DEFAULT_MINIMUM_SCAN_LENGTH = 4;

    /**
     * Decides whether a series of keystrokes looks like a scanner. People cannot type faster than the gap limit.
     * @param {number[]} keystrokeTimes millisecond timestamps of each printable key, in order
     */
    function looksLikeScan(keystrokeTimes, minimumLength, maximumGap) {
        const minimumScanLength = minimumLength ?? DEFAULT_MINIMUM_SCAN_LENGTH;
        const maximumGapMilliseconds = maximumGap ?? DEFAULT_MAXIMUM_MILLISECONDS_BETWEEN_KEYS;
        if (!Array.isArray(keystrokeTimes) || keystrokeTimes.length < minimumScanLength) {
            return false;
        }
        for (let index = 1; index < keystrokeTimes.length; index++) {
            if (keystrokeTimes[index] - keystrokeTimes[index - 1] > maximumGapMilliseconds) {
                return false;
            }
        }
        return true;
    }

    /** Removes a leading prefix and a trailing suffix that some scanners add (for example "~" and "#"). */
    function stripScanAffixes(scannedText, prefix, suffix) {
        let cleanedText = scannedText ?? '';
        if (prefix && cleanedText.startsWith(prefix)) {
            cleanedText = cleanedText.substring(prefix.length);
        }
        if (suffix && cleanedText.endsWith(suffix)) {
            cleanedText = cleanedText.substring(0, cleanedText.length - suffix.length);
        }
        return cleanedText;
    }

    /** Returns the index of the field to focus after the current one, or -1 when the current one is the last. */
    function indexOfNextField(fieldIsUsable, currentIndex) {
        for (let index = currentIndex + 1; index < fieldIsUsable.length; index++) {
            if (fieldIsUsable[index]) {
                return index;
            }
        }
        return -1;
    }

    const keystrokeTimesByInput = new WeakMap();

    function isUsable(element) {
        return !element.disabled && !element.readOnly && element.type !== 'hidden' && element.offsetParent !== null;
    }

    function usableFieldsInGroup(group) {
        return Array.from(group.querySelectorAll('input, select, textarea')).filter(isUsable);
    }

    // Blazor binds on "input"/"change", so setting .value alone would not reach the component.
    function setValueAndNotify(input, newValue) {
        const valueSetter = Object.getOwnPropertyDescriptor(Object.getPrototypeOf(input), 'value').set;
        valueSetter.call(input, newValue);
        input.dispatchEvent(new Event('input', { bubbles: true }));
        input.dispatchEvent(new Event('change', { bubbles: true }));
    }

    function advanceFrom(input) {
        const group = input.closest('[data-mes-autoadvance-group]');
        if (!group) {
            return false;
        }
        const fields = usableFieldsInGroup(group);
        const nextIndex = indexOfNextField(fields.map(() => true), fields.indexOf(input));
        if (nextIndex >= 0) {
            fields[nextIndex].focus();
            if (typeof fields[nextIndex].select === 'function') {
                fields[nextIndex].select();
            }
            return true;
        }
        const submitButton = group.querySelector('[data-mes-submit]');
        if (submitButton) {
            submitButton.click();
        }
        return true;
    }

    function onKeyDown(event) {
        const input = event.target;
        if (!(input instanceof HTMLInputElement)) {
            return;
        }
        if (input.hasAttribute('data-mes-scan') && event.key.length === 1) {
            const times = keystrokeTimesByInput.get(input) ?? [];
            times.push(event.timeStamp);
            keystrokeTimesByInput.set(input, times);
        }
        if (event.key !== 'Enter') {
            return;
        }
        if (input.hasAttribute('data-mes-scan')) {
            const times = keystrokeTimesByInput.get(input) ?? [];
            keystrokeTimesByInput.delete(input);
            const cleanedText = stripScanAffixes(
                input.value,
                input.getAttribute('data-mes-scan-prefix'),
                input.getAttribute('data-mes-scan-suffix'));
            if (cleanedText !== input.value) {
                setValueAndNotify(input, cleanedText);
            }
            input.dataset.mesLastInputWasScan = looksLikeScan(times) ? 'true' : 'false';
        }
        if (input.closest('[data-mes-autoadvance-group]')) {
            event.preventDefault();
            advanceFrom(input);
        }
    }

    function onInput(event) {
        const input = event.target;
        if (input instanceof HTMLInputElement
            && input.hasAttribute('data-mes-autoadvance-when-full')
            && input.maxLength > 0
            && input.value.length >= input.maxLength) {
            advanceFrom(input);
        }
    }

    function install() {
        document.addEventListener('keydown', onKeyDown, true);
        document.addEventListener('input', onInput, true);
    }

    const api = { looksLikeScan, stripScanAffixes, indexOfNextField, setValueAndNotify, install };
    root.mesPortal = Object.assign(root.mesPortal || {}, { scanInput: api });
    if (typeof module !== 'undefined') { module.exports = api; }
})(typeof window !== 'undefined' ? window : globalThis);
