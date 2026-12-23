// On-screen numeric keypad for touch terminals without a keyboard.
//
//   <input data-mes-keypad data-mes-decimals="2" data-mes-allow-negative />
//
// Tapping a marked field opens a keypad at the bottom of the screen. Works together with data-mes-numeric.
(function (root) {
    'use strict';

    /**
     * Applies one key press to the current text and returns the new text.
     * Keys: '0'-'9', '.', '-', 'Backspace', 'Clear'.
     */
    function applyKeypadKey(currentText, key, options) {
        const text = currentText ?? '';
        const maximumDecimals = options?.decimals ?? 0;
        if (key === 'Clear') {
            return '';
        }
        if (key === 'Backspace') {
            return text.substring(0, text.length - 1);
        }
        if (key === '-') {
            if (!options?.allowNegative) {
                return text;
            }
            return text.startsWith('-') ? text.substring(1) : '-' + text;
        }
        if (key === '.') {
            return maximumDecimals > 0 && !text.includes('.') ? (text === '' || text === '-' ? text + '0.' : text + '.') : text;
        }
        if (key >= '0' && key <= '9' && key.length === 1) {
            const decimalPart = text.includes('.') ? text.split('.')[1] : null;
            return decimalPart !== null && decimalPart.length >= maximumDecimals ? text : text + key;
        }
        return text;
    }

    let keypadElement = null;
    let activeInput = null;

    function setValueAndNotify(input, newValue) {
        const valueSetter = Object.getOwnPropertyDescriptor(Object.getPrototypeOf(input), 'value').set;
        valueSetter.call(input, newValue);
        input.dispatchEvent(new Event('input', { bubbles: true }));
        input.dispatchEvent(new Event('change', { bubbles: true }));
    }

    function buildKeypad() {
        const keypad = document.createElement('div');
        keypad.className = 'mes-keypad';
        keypad.hidden = true;
        // Keep focus in the input while a key is tapped.
        keypad.addEventListener('mousedown', (event) => event.preventDefault());
        const keyLabels = ['7', '8', '9', 'Backspace', '4', '5', '6', 'Clear', '1', '2', '3', '-', '0', '.', 'Done'];
        keyLabels.forEach((keyLabel) => {
            const button = document.createElement('button');
            button.type = 'button';
            button.textContent = keyLabel === 'Backspace' ? '\u232b' : keyLabel;
            button.setAttribute('data-key', keyLabel);
            keypad.appendChild(button);
        });
        keypad.addEventListener('click', (event) => {
            const button = event.target.closest('button[data-key]');
            if (!button || !activeInput) {
                return;
            }
            const key = button.getAttribute('data-key');
            if (key === 'Done') {
                hideKeypad();
                return;
            }
            const options = {
                decimals: Number(activeInput.getAttribute('data-mes-decimals') ?? 0),
                allowNegative: activeInput.hasAttribute('data-mes-allow-negative'),
            };
            setValueAndNotify(activeInput, applyKeypadKey(activeInput.value, key, options));
        });
        document.body.appendChild(keypad);
        return keypad;
    }

    function hideKeypad() {
        if (keypadElement) {
            keypadElement.hidden = true;
        }
        activeInput = null;
    }

    function onFocusIn(event) {
        const input = event.target;
        if (input instanceof HTMLInputElement && input.hasAttribute('data-mes-keypad')) {
            activeInput = input;
            input.setAttribute('inputmode', 'none');
            keypadElement = keypadElement ?? buildKeypad();
            keypadElement.hidden = false;
        } else if (keypadElement && !keypadElement.contains(event.target)) {
            hideKeypad();
        }
    }

    function install() {
        document.addEventListener('focusin', onFocusIn);
        document.addEventListener('keydown', (event) => { if (event.key === 'Escape') { hideKeypad(); } });
    }

    const api = { applyKeypadKey, install };
    root.mesPortal = Object.assign(root.mesPortal || {}, { keypad: api });
    if (typeof module !== 'undefined') { module.exports = api; }
})(typeof window !== 'undefined' ? window : globalThis);
