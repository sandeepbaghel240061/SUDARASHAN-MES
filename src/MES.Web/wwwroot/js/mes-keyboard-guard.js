// Optional kiosk protection and a few global shortcuts.
//
// Kiosk mode (add data-mes-kiosk to <body>, or set Portal:KioskMode) stops accidental navigation on shared shopfloor
// terminals: Backspace outside a text field, Alt+Left/Right, and the browser context menu outside fields.
// The "/" shortcut (always on) jumps to the search box of the current screen.
(function (root) {
    'use strict';

    const TEXT_INPUT_TYPES = ['text', 'password', 'search', 'email', 'tel', 'url', 'number', 'date', 'time',
        'datetime-local', 'month', 'week', 'color', 'file'];

    function isEditableTarget(tagName, inputType, isContentEditable) {
        const upperTagName = (tagName || '').toUpperCase();
        if (isContentEditable || upperTagName === 'TEXTAREA' || upperTagName === 'SELECT') {
            return true;
        }
        return upperTagName === 'INPUT' && TEXT_INPUT_TYPES.includes((inputType || 'text').toLowerCase());
    }

    /**
     * True when a key press would leave the page or is otherwise unsafe on a kiosk terminal.
     * @param {{key:string, altKey:boolean}} keyInfo
     */
    function isNavigationKeyBlocked(keyInfo, targetIsEditable) {
        if (keyInfo.key === 'Backspace' && !targetIsEditable) {
            return true;
        }
        return keyInfo.altKey && (keyInfo.key === 'ArrowLeft' || keyInfo.key === 'ArrowRight');
    }

    function isSearchShortcut(keyInfo, targetIsEditable) {
        return keyInfo.key === '/' && !targetIsEditable && !keyInfo.ctrlKey && !keyInfo.altKey && !keyInfo.metaKey;
    }

    function isKioskMode() {
        return document.body && document.body.hasAttribute('data-mes-kiosk');
    }

    function targetIsEditable(target) {
        return isEditableTarget(target.tagName, target.type, target.isContentEditable);
    }

    function focusSearchBox() {
        const searchBox = document.querySelector('input[data-mes-search], input[type="search"], .mud-input-slot[placeholder*="earch"]');
        if (searchBox) {
            searchBox.focus();
            return true;
        }
        return false;
    }

    function onKeyDown(event) {
        const editable = targetIsEditable(event.target);
        if (isKioskMode() && isNavigationKeyBlocked(event, editable)) {
            event.preventDefault();
            return;
        }
        if (isSearchShortcut(event, editable) && focusSearchBox()) {
            event.preventDefault();
        }
    }

    function onContextMenu(event) {
        if (isKioskMode() && !targetIsEditable(event.target)) {
            event.preventDefault();
        }
    }

    function install() {
        document.addEventListener('keydown', onKeyDown);
        document.addEventListener('contextmenu', onContextMenu);
    }

    const api = { isEditableTarget, isNavigationKeyBlocked, isSearchShortcut, install };
    root.mesPortal = Object.assign(root.mesPortal || {}, { keyboardGuard: api });
    if (typeof module !== 'undefined') { module.exports = api; }
})(typeof window !== 'undefined' ? window : globalThis);
