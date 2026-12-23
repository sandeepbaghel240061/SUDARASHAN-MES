// Starts every portal helper. Load after the individual mes-*.js files.
(function (root) {
    'use strict';

    function installAll() {
        const helpers = root.mesPortal || {};
        Object.keys(helpers).forEach((helperName) => {
            if (typeof helpers[helperName].install === 'function') {
                helpers[helperName].install();
            }
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', installAll);
    } else {
        installAll();
    }
})(window);
