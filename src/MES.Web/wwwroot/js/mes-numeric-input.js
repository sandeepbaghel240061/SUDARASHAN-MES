// Numeric-only fields with a range check and no pop-up alerts.
//
//   <input data-mes-numeric data-mes-min="0" data-mes-max="9999" data-mes-decimals="2" data-mes-allow-negative />
//
// Unwanted characters are removed as the user types. When the field loses focus a value outside the range is
// flagged (red outline, message in the tooltip) instead of interrupting with an alert box.
(function (root) {
    'use strict';

    /** Keeps digits, one decimal separator (limited to the allowed decimals) and an optional leading minus. */
    function sanitizeNumericText(text, options) {
        const allowNegative = options?.allowNegative === true;
        const maximumDecimals = options?.decimals ?? 0;
        let negativeSign = '';
        let workingText = text ?? '';
        if (allowNegative && workingText.trimStart().startsWith('-')) {
            negativeSign = '-';
        }
        workingText = workingText.replace(/,/g, '.');
        let wholePart = '';
        let decimalPart = '';
        let decimalSeparatorSeen = false;
        for (const character of workingText) {
            if (character >= '0' && character <= '9') {
                if (decimalSeparatorSeen) {
                    decimalPart += character;
                } else {
                    wholePart += character;
                }
            } else if (character === '.' && maximumDecimals > 0 && !decimalSeparatorSeen) {
                decimalSeparatorSeen = true;
            }
        }
        decimalPart = decimalPart.substring(0, maximumDecimals);
        return negativeSign + wholePart + (decimalSeparatorSeen ? '.' + decimalPart : '');
    }

    /** Returns an error message, or null when the text is empty or within range. */
    function validateNumericRange(text, minimum, maximum) {
        if (text === null || text === undefined || text === '' || text === '-' || text === '.') {
            return null;
        }
        const value = Number(text);
        if (Number.isNaN(value)) {
            return 'Enter a number.';
        }
        const hasMinimum = minimum !== null && minimum !== undefined && !Number.isNaN(minimum);
        const hasMaximum = maximum !== null && maximum !== undefined && !Number.isNaN(maximum);
        if (hasMinimum && hasMaximum && (value < minimum || value > maximum)) {
            return `Enter a value from ${minimum} to ${maximum}.`;
        }
        if (hasMinimum && value < minimum) {
            return `Enter a value of at least ${minimum}.`;
        }
        if (hasMaximum && value > maximum) {
            return `Enter a value of at most ${maximum}.`;
        }
        return null;
    }

    function readOptions(input) {
        const minimumAttribute = input.getAttribute('data-mes-min');
        const maximumAttribute = input.getAttribute('data-mes-max');
        return {
            allowNegative: input.hasAttribute('data-mes-allow-negative'),
            decimals: Number(input.getAttribute('data-mes-decimals') ?? 0),
            minimum: minimumAttribute === null ? null : Number(minimumAttribute),
            maximum: maximumAttribute === null ? null : Number(maximumAttribute),
        };
    }

    function onInput(event) {
        const input = event.target;
        if (!(input instanceof HTMLInputElement) || !input.hasAttribute('data-mes-numeric')) {
            return;
        }
        const cleanedText = sanitizeNumericText(input.value, readOptions(input));
        if (cleanedText !== input.value) {
            input.value = cleanedText;
        }
    }

    function onFocusOut(event) {
        const input = event.target;
        if (!(input instanceof HTMLInputElement) || !input.hasAttribute('data-mes-numeric')) {
            return;
        }
        const options = readOptions(input);
        const message = validateNumericRange(input.value, options.minimum, options.maximum);
        input.classList.toggle('mes-input-invalid', message !== null);
        input.setAttribute('aria-invalid', message === null ? 'false' : 'true');
        if (message === null) {
            input.removeAttribute('title');
        } else {
            input.setAttribute('title', message);
        }
    }

    function install() {
        document.addEventListener('input', onInput, true);
        document.addEventListener('focusout', onFocusOut, true);
    }

    const api = { sanitizeNumericText, validateNumericRange, install };
    root.mesPortal = Object.assign(root.mesPortal || {}, { numericInput: api });
    if (typeof module !== 'undefined') { module.exports = api; }
})(typeof window !== 'undefined' ? window : globalThis);
