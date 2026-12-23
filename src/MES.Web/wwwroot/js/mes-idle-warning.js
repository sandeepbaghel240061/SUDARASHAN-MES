// Idle session warning and automatic sign-out for shared terminals.
//
// Turn it on with Portal:IdleTimeoutMinutes in appsettings (0 = off). After the timeout minus the warning period of
// no mouse, key or touch activity a banner counts down; "Stay signed in" resets the timer. When time runs out the
// sign-out form of the top bar is submitted, which really ends the session on the server.
(function (root) {
    'use strict';

    const WARNING_SECONDS = 60;

    /**
     * @returns {{state:'active'|'warning'|'expired', secondsLeft:number}}
     */
    function computeIdleState(nowMilliseconds, lastActivityMilliseconds, timeoutMilliseconds, warningMilliseconds) {
        const idleMilliseconds = Math.max(0, nowMilliseconds - lastActivityMilliseconds);
        const remainingMilliseconds = timeoutMilliseconds - idleMilliseconds;
        if (remainingMilliseconds <= 0) {
            return { state: 'expired', secondsLeft: 0 };
        }
        const secondsLeft = Math.ceil(remainingMilliseconds / 1000);
        if (remainingMilliseconds <= warningMilliseconds) {
            return { state: 'warning', secondsLeft };
        }
        return { state: 'active', secondsLeft };
    }

    function formatCountdown(totalSeconds) {
        const clampedSeconds = Math.max(0, totalSeconds);
        const minutes = Math.floor(clampedSeconds / 60);
        const seconds = clampedSeconds % 60;
        return minutes + ':' + String(seconds).padStart(2, '0');
    }

    function createBanner(onStaySignedIn) {
        const banner = document.createElement('div');
        banner.className = 'mes-idle-banner';
        banner.setAttribute('role', 'alert');
        banner.hidden = true;
        const message = document.createElement('span');
        const stayButton = document.createElement('button');
        stayButton.type = 'button';
        stayButton.textContent = 'Stay signed in';
        stayButton.addEventListener('click', onStaySignedIn);
        banner.append(message, stayButton);
        document.body.appendChild(banner);
        return { banner, message };
    }

    function signOut() {
        const signOutForm = document.querySelector('form[action="/account/logout"]');
        if (signOutForm) {
            signOutForm.submit();
        } else {
            window.location.href = '/account/login';
        }
    }

    function start(timeoutMinutes) {
        const timeoutMilliseconds = timeoutMinutes * 60 * 1000;
        const warningMilliseconds = Math.min(WARNING_SECONDS * 1000, timeoutMilliseconds / 2);
        let lastActivityMilliseconds = Date.now();
        const resetTimer = () => { lastActivityMilliseconds = Date.now(); };
        const { banner, message } = createBanner(resetTimer);

        ['mousemove', 'keydown', 'touchstart', 'pointerdown'].forEach((eventName) => {
            // While the warning is visible only the button counts, so a passing mouse move cannot hide it.
            document.addEventListener(eventName, () => { if (banner.hidden) { resetTimer(); } }, { passive: true });
        });

        window.setInterval(() => {
            const result = computeIdleState(Date.now(), lastActivityMilliseconds, timeoutMilliseconds, warningMilliseconds);
            banner.hidden = result.state === 'active';
            if (result.state === 'warning') {
                message.textContent = 'You will be signed out in ' + formatCountdown(result.secondsLeft) + ' because of inactivity. ';
            } else if (result.state === 'expired') {
                signOut();
            }
        }, 1000);
    }

    function install() {
        const timeoutMinutes = Number(document.body.getAttribute('data-mes-idle-minutes') ?? 0);
        if (Number.isFinite(timeoutMinutes) && timeoutMinutes > 0 && !document.querySelector('.mes-idle-banner')) {
            start(timeoutMinutes);
        }
    }

    const api = { computeIdleState, formatCountdown, install };
    root.mesPortal = Object.assign(root.mesPortal || {}, { idleWarning: api });
    if (typeof module !== 'undefined') { module.exports = api; }
})(typeof window !== 'undefined' ? window : globalThis);
