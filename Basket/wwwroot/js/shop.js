(function () {
    var rootId = 'shop-root';
    var queue = [];
    var busy = false;
    var refreshing = false;

    function getRoot() {
        return document.getElementById(rootId);
    }

    function hasOpenDialog() {
        var dialogs = document.querySelectorAll('dialog[open]');
        return dialogs && dialogs.length > 0;
    }

    function showMessage(text) {
        var root = getRoot();
        if (!root) return;
        var box = root.querySelector('#shop-message');
        if (!box) return;
        box.className = '';
        box.innerHTML = '<div class="app-banner app-banner-off" role="alert"><div class="app-banner-icon"><span class="material-symbols-outlined" aria-hidden="true">warning</span></div><div><p class="app-banner-title"></p></div></div>';
        var title = box.querySelector('.app-banner-title');
        if (title) title.textContent = text;
    }

    function clearBusyButton(button) {
        if (!button) return;
        button.removeAttribute('aria-busy');
        button.disabled = false;
    }

    function tokenFromForm(form) {
        var input = form.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    function focusKey(el) {
        if (!el) return null;
        if (el.id) return { type: 'id', value: el.id };
        var itemId = el.getAttribute && el.getAttribute('data-item-id');
        if (itemId) return { type: 'check', value: itemId };
        var dialog = el.getAttribute && el.getAttribute('data-open-dialog');
        if (dialog) return { type: 'open-dialog', value: dialog };
        var refresh = el.getAttribute && el.hasAttribute('data-shop-refresh');
        if (refresh) return { type: 'refresh', value: '1' };
        return null;
    }

    function restoreFocus(key) {
        if (!key) return;
        var root = getRoot();
        if (!root) return;
        var el = null;
        if (key.type === 'id') el = root.querySelector('#' + CSS.escape(key.value));
        else if (key.type === 'check') el = root.querySelector('[data-item-id="' + CSS.escape(key.value) + '"]');
        else if (key.type === 'open-dialog') el = root.querySelector('[data-open-dialog="' + CSS.escape(key.value) + '"]');
        else if (key.type === 'refresh') el = root.querySelector('[data-shop-refresh]');
        if (el && typeof el.focus === 'function') {
            try { el.focus(); } catch (e) { }
        }
    }

    async function refreshRoot() {
        if (refreshing || hasOpenDialog() || queue.length > 0 || busy) return;
        refreshing = true;
        var key = focusKey(document.activeElement);
        var scrollY = window.scrollY;
        try {
            var response = await fetch('/List/Shop', {
                method: 'GET',
                headers: { 'X-Requested-With': 'fetch' },
                credentials: 'same-origin'
            });
            if (!response.ok) {
                refreshing = false;
                return;
            }
            var html = await response.text();
            var parser = new DOMParser();
            var doc = parser.parseFromString(html, 'text/html');
            var next = doc.getElementById(rootId);
            var current = getRoot();
            if (!next || !current) {
                refreshing = false;
                return;
            }
            current.innerHTML = next.innerHTML;
            window.scrollTo(0, scrollY);
            restoreFocus(key);
        } catch (e) {
            // ignore refresh errors
        } finally {
            refreshing = false;
        }
    }

    function enqueue(form, button) {
        queue.push({ form: form, button: button });
        if (!busy) {
            drain();
        }
    }

    async function drain() {
        if (busy) return;
        var item = queue.shift();
        if (!item) {
            await refreshRoot();
            return;
        }

        busy = true;
        var form = item.form;
        var button = item.button;
        if (button) {
            button.setAttribute('aria-busy', 'true');
            button.disabled = true;
        }

        try {
            var formData = new FormData(form);
            var response = await fetch(form.action, {
                method: 'POST',
                body: new URLSearchParams(formData),
                headers: {
                    'X-Requested-With': 'fetch',
                    'RequestVerificationToken': tokenFromForm(form)
                },
                credentials: 'same-origin'
            });

            if (response.status === 404) {
                showMessage('The list changed. Reloading.');
                window.setTimeout(function () { window.location.reload(); }, 1000);
                queue = [];
                busy = false;
                return;
            }

            if (!response.ok) {
                clearBusyButton(button);
                showMessage('Could not update. Check your connection.');
                busy = false;
                if (queue.length === 0) {
                    return;
                }
                // continue processing remaining queued requests
                busy = false;
                drain();
                return;
            }

            clearBusyButton(button);
            busy = false;
            drain();
        } catch (e) {
            clearBusyButton(button);
            showMessage('Could not update. Check your connection.');
            busy = false;
            // no row changes; keep queue? better drop to avoid stuck state
            queue = [];
        }
    }

    function onSubmit(event) {
        var form = event.target;
        if (!form || !form.matches || !form.matches('[data-shop-check-form]')) return;
        event.preventDefault();
        var button = form.querySelector('button[type="submit"]');
        enqueue(form, button);
    }

    function onClick(event) {
        var target = event.target;
        if (!target) return;

        var close = target.closest ? target.closest('[data-close-dialog]') : null;
        if (close) {
            event.preventDefault();
            var dialog = close.closest('dialog');
            if (dialog && typeof dialog.close === 'function') dialog.close();
            return;
        }

        var open = target.closest ? target.closest('[data-open-dialog]') : null;
        if (open) {
            var dialogId = open.getAttribute('data-open-dialog');
            var dialogEl = dialogId ? document.getElementById(dialogId) : null;
            if (dialogEl && typeof dialogEl.showModal === 'function') {
                event.preventDefault();
                dialogEl.showModal();
            }
            return;
        }

        var refresh = target.closest ? target.closest('[data-shop-refresh]') : null;
        if (refresh) {
            event.preventDefault();
            refreshRoot();
        }
    }

    function bind() {
        var root = getRoot();
        if (!root) return;
        root.addEventListener('submit', onSubmit);
        root.addEventListener('click', onClick);

        document.addEventListener('visibilitychange', function () {
            if (document.visibilityState === 'visible') {
                refreshRoot();
            }
        });
        window.addEventListener('pageshow', function () {
            refreshRoot();
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', bind);
    } else {
        bind();
    }
})();
