(function () {
    var form = document.getElementById('split-form');
    if (!form) {
        return;
    }

    var previewUrl = form.getAttribute('data-preview-url');
    var totalUnits = parseInt(form.getAttribute('data-total-units') || '0', 10);
    var modeInputs = Array.prototype.slice.call(form.querySelectorAll('[data-mode-input]'));
    var rows = Array.prototype.slice.call(form.querySelectorAll('[data-person-row]'));
    var assigned = document.getElementById('split-assigned');
    var errorBox = document.getElementById('split-error');
    var nextButton = document.getElementById('split-next');
    var tokenInput = form.querySelector('input[name="__RequestVerificationToken"]');
    var token = tokenInput ? tokenInput.value : '';
    var controller = null;

    function currentMode() {
        for (var i = 0; i < modeInputs.length; i++) {
            if (modeInputs[i].checked) {
                return modeInputs[i].value;
            }
        }
        return 'everyone';
    }

    function isStepperMode() {
        return currentMode() === 'some' && totalUnits > 1;
    }

    function setVisible(row, selector, visible) {
        var el = row.querySelector(selector);
        if (!el) {
            return;
        }
        el.classList.toggle('d-none', !visible);
    }

    function updateModeUi() {
        var mode = currentMode();
        rows.forEach(function (row) {
            setVisible(row, '[data-control="one"]', mode === 'one');
            setVisible(row, '[data-control="some-check"]', mode === 'some' && totalUnits === 1);
            setVisible(row, '[data-control="some-stepper"]', mode === 'some' && totalUnits > 1);
            setVisible(row, '[data-control="everyone"]', mode === 'everyone');
        });
        if (assigned) {
            assigned.textContent = isStepperMode() ? assigned.textContent : '';
        }
    }

    function readUnits() {
        var mode = currentMode();
        var units = [];
        rows.forEach(function (row) {
            var userId = row.getAttribute('data-user-id');
            var value = 0;
            if (mode === 'everyone') {
                value = 1;
            } else if (mode === 'one') {
                var radio = row.querySelector('[data-one-input]');
                value = radio && radio.checked ? 1 : 0;
            } else if (totalUnits === 1) {
                var check = row.querySelector('[data-some-check]');
                value = check && check.checked ? 1 : 0;
            } else {
                var input = row.querySelector('[data-stepper-input]');
                value = parseInt(input ? input.value : '0', 10);
                if (isNaN(value) || value < 0) {
                    value = 0;
                }
            }
            units.push({ userId: userId, value: value });
        });
        return units;
    }

    function applyPreview(data) {
        if (assigned) {
            assigned.textContent = data.assignedText || '';
        }
        if (errorBox) {
            errorBox.textContent = data.message || '';
        }
        if (Array.isArray(data.people)) {
            data.people.forEach(function (person) {
                var amount = form.querySelector('[data-amount-for="' + CSS.escape(person.userId) + '"]');
                if (amount) {
                    amount.textContent = person.amountText;
                }
            });
        }
        if (nextButton) {
            nextButton.disabled = !data.valid;
        }
        updateAvatarState();
    }

    function updateAvatarState() {
        var mode = currentMode();
        rows.forEach(function (row) {
            var avatar = row.querySelector('[data-person-avatar]');
            if (!avatar) {
                return;
            }
            var active = mode === 'everyone';
            if (mode === 'one') {
                var radio = row.querySelector('[data-one-input]');
                active = !!(radio && radio.checked);
            } else if (mode === 'some' && totalUnits === 1) {
                var check = row.querySelector('[data-some-check]');
                active = !!(check && check.checked);
            } else if (mode === 'some') {
                var input = row.querySelector('[data-stepper-input]');
                var value = parseInt(input ? input.value : '0', 10);
                active = value > 0;
            }
            avatar.classList.toggle('app-avatar-active', active);
        });
    }

    function requestPreview() {
        if (!previewUrl) {
            return;
        }

        var values = readUnits();
        var payload = {
            units: values.map(function (x) { return x.value; }),
            requireTotal: isStepperMode()
        };

        if (controller) {
            controller.abort();
        }
        controller = new AbortController();

        fetch(previewUrl, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': token
            },
            body: JSON.stringify(payload),
            signal: controller.signal
        })
        .then(function (response) {
            if (!response.ok) {
                throw new Error('bad response');
            }
            return response.json();
        })
        .then(function (data) {
            applyPreview(data);
        })
        .catch(function (err) {
            if (err && err.name === 'AbortError') {
                return;
            }
            if (errorBox) {
                errorBox.textContent = 'Could not update the amounts. Check your connection.';
            }
            if (nextButton) {
                nextButton.disabled = false;
            }
        });
    }

    function setStepperValue(row, next) {
        var value = next;
        if (value < 0) value = 0;
        if (value > totalUnits) value = totalUnits;
        var input = row.querySelector('[data-stepper-input]');
        var text = row.querySelector('[data-stepper-value]');
        if (input) input.value = String(value);
        if (text) text.textContent = String(value);
    }

    rows.forEach(function (row) {
        var minus = row.querySelector('[data-stepper-minus]');
        var plus = row.querySelector('[data-stepper-plus]');
        var input = row.querySelector('[data-stepper-input]');
        if (minus) {
            minus.addEventListener('click', function () {
                var value = parseInt(input ? input.value : '0', 10) || 0;
                setStepperValue(row, value - 1);
                updateAvatarState();
                requestPreview();
            });
        }
        if (plus) {
            plus.addEventListener('click', function () {
                var value = parseInt(input ? input.value : '0', 10) || 0;
                setStepperValue(row, value + 1);
                updateAvatarState();
                requestPreview();
            });
        }
    });

    modeInputs.forEach(function (input) {
        input.addEventListener('change', function () {
            updateModeUi();
            updateAvatarState();
            requestPreview();
        });
    });

    form.querySelectorAll('[data-one-input], [data-some-check]').forEach(function (input) {
        input.addEventListener('change', function () {
            updateAvatarState();
            requestPreview();
        });
    });

    var restDialog = document.getElementById('split-rest-dialog');
    var restOpen = document.querySelector('[data-split-rest-open]');
    var restCancel = document.querySelector('[data-split-rest-cancel]');
    if (restDialog && restOpen && restCancel) {
        restOpen.addEventListener('click', function () {
            if (typeof restDialog.showModal === 'function') {
                restDialog.showModal();
            }
        });
        restCancel.addEventListener('click', function () {
            restDialog.close();
        });
    }

    updateModeUi();
    updateAvatarState();
    requestPreview();
})();
