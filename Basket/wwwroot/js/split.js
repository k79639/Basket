(function () {
    var form = document.getElementById('split-form');
    if (!form) {
        return;
    }

    var previewUrl = form.getAttribute('data-preview-url');
    var totalUnits = parseInt(form.getAttribute('data-total-units') || '0', 10);
    var initiallySplit = form.getAttribute('data-initially-split') === 'true';
    var modeInputs = Array.prototype.slice.call(form.querySelectorAll('[data-mode-input]'));
    var styleInputs = Array.prototype.slice.call(form.querySelectorAll('[data-style-input]'));
    var styleBox = form.querySelector('[data-style-options]');
    var unitsLabel = form.querySelector('[data-units-label]');
    var rows = Array.prototype.slice.call(form.querySelectorAll('[data-person-row]'));
    var assigned = document.getElementById('split-assigned');
    var errorBox = document.getElementById('split-error');
    var nextButton = document.getElementById('split-next');
    var tokenInput = form.querySelector('input[name="__RequestVerificationToken"]');
    var token = tokenInput ? tokenInput.value : '';
    var controller = null;
    var lastShareStyle = readShareStyle();
    var preview = {
        valid: !(nextButton && nextButton.disabled),
        assignedText: assigned ? assigned.textContent : '',
        message: errorBox ? errorBox.textContent : '',
        people: null
    };

    function readMode() {
        for (var i = 0; i < modeInputs.length; i++) {
            if (modeInputs[i].checked) {
                return modeInputs[i].value;
            }
        }
        return 'everyone';
    }

    function readShareStyle() {
        if (totalUnits <= 1 || readMode() !== 'some') {
            return 'equal';
        }
        for (var i = 0; i < styleInputs.length; i++) {
            if (styleInputs[i].checked) {
                return styleInputs[i].value;
            }
        }
        return 'equal';
    }

    function isUnitsStyle(mode, shareStyle) {
        return mode === 'some' && totalUnits > 1 && shareStyle === 'units';
    }

    function setHidden(el, hidden) {
        if (el) {
            el.hidden = hidden;
        }
    }

    function amountElement(userId) {
        var all = form.querySelectorAll('[data-amount-for]');
        for (var i = 0; i < all.length; i++) {
            if (all[i].getAttribute('data-amount-for') === userId) {
                return all[i];
            }
        }
        return null;
    }

    function updateAvatar(row, mode, unitsStyle) {
        var avatar = row.querySelector('[data-person-avatar]');
        if (!avatar) {
            return;
        }
        var active = mode === 'everyone';
        if (mode === 'one') {
            var radio = row.querySelector('[data-one-input]');
            active = !!(radio && radio.checked);
        } else if (mode === 'some' && !unitsStyle) {
            var check = row.querySelector('[data-some-check]');
            active = !!(check && check.checked);
        } else if (mode === 'some') {
            var input = row.querySelector('[data-stepper-input]');
            var value = parseInt(input ? input.value : '0', 10);
            active = !isNaN(value) && value > 0;
        }
        avatar.classList.toggle('app-avatar-active', active);
    }

    function readUnits(mode, unitsStyle) {
        var units = [];
        rows.forEach(function (row) {
            var userId = row.getAttribute('data-user-id');
            var value = 0;
            if (mode === 'everyone') {
                value = 1;
            } else if (mode === 'one') {
                var radio = row.querySelector('[data-one-input]');
                value = radio && radio.checked ? 1 : 0;
            } else if (!unitsStyle) {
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

    function stepperSum() {
        var sum = 0;
        rows.forEach(function (row) {
            var input = row.querySelector('[data-stepper-input]');
            var value = parseInt(input ? input.value : '0', 10);
            if (!isNaN(value) && value > 0) {
                sum += value;
            }
        });
        return sum;
    }

    function syncStepperButtons(unitsStyle) {
        if (!unitsStyle) {
            return;
        }

        var sum = stepperSum();
        rows.forEach(function (row) {
            var input = row.querySelector('[data-stepper-input]');
            var minus = row.querySelector('[data-stepper-minus]');
            var plus = row.querySelector('[data-stepper-plus]');
            var value = parseInt(input ? input.value : '0', 10);
            if (isNaN(value) || value < 0) {
                value = 0;
            }

            var canMinus = value > 0;
            var canPlus = sum < totalUnits && value < totalUnits;

            if (minus) {
                minus.disabled = !canMinus;
                minus.setAttribute('aria-disabled', canMinus ? 'false' : 'true');
            }

            if (plus) {
                plus.disabled = !canPlus;
                plus.setAttribute('aria-disabled', canPlus ? 'false' : 'true');
            }
        });
    }

    function render() {
        var mode = readMode();
        var shareStyle = readShareStyle();
        var showStyleButtons = mode === 'some' && totalUnits > 1;
        var unitsStyle = isUnitsStyle(mode, shareStyle);
        var equalSome = mode === 'some' && !unitsStyle;

        setHidden(styleBox, !showStyleButtons);
        setHidden(unitsLabel, !unitsStyle);

        rows.forEach(function (row) {
            setHidden(row.querySelector('[data-control="one"]'), mode !== 'one');
            setHidden(row.querySelector('[data-control="some-check"]'), !equalSome);
            setHidden(row.querySelector('[data-control="some-stepper"]'), !unitsStyle);
            setHidden(row.querySelector('[data-control="everyone"]'), mode !== 'everyone');
            updateAvatar(row, mode, unitsStyle);
        });

        var assignedText = unitsStyle ? (preview.assignedText || '') : '';
        if (assigned) {
            assigned.textContent = assignedText;
            setHidden(assigned, !unitsStyle);
        }

        var message = preview.message || '';
        if (!unitsStyle && message.indexOf('Give out all ') === 0) {
            message = '';
        }
        if (errorBox) {
            errorBox.textContent = message;
            setHidden(errorBox, !message);
        }

        if (nextButton) {
            nextButton.disabled = !preview.valid;
        }

        syncStepperButtons(unitsStyle);
    }

    function applyAmounts(people) {
        if (!Array.isArray(people)) {
            return;
        }
        people.forEach(function (person) {
            if (!person || !person.userId) {
                return;
            }
            var amount = amountElement(person.userId);
            if (amount) {
                amount.textContent = person.amountText;
            }
        });
    }

    function requestPreview() {
        if (!previewUrl) {
            return;
        }

        var mode = readMode();
        var shareStyle = readShareStyle();
        var unitsStyle = isUnitsStyle(mode, shareStyle);
        var values = readUnits(mode, unitsStyle);
        var payload = {
            units: values.map(function (x) { return x.value; }),
            requireTotal: unitsStyle
        };

        function showConnectionError() {
            preview = {
                valid: true,
                assignedText: preview.assignedText,
                message: 'Could not update the amounts. Check your connection.',
                people: null
            };
            render();
        }

        try {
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
                preview = {
                    valid: !!data.valid,
                    assignedText: data.assignedText || '',
                    message: data.message || '',
                    people: Array.isArray(data.people) ? data.people : null
                };
                applyAmounts(preview.people);
                render();
            })
            .catch(function (err) {
                if (err && err.name === 'AbortError') {
                    return;
                }
                showConnectionError();
            });
        } catch (err) {
            showConnectionError();
        }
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

    function setAllSteppers(value) {
        rows.forEach(function (row) {
            setStepperValue(row, value);
        });
    }

    function syncStyleState() {
        var style = readShareStyle();
        if (lastShareStyle === 'equal' && style === 'units') {
            if (stepperSum() !== totalUnits) {
                setAllSteppers(0);
            }
        } else if (lastShareStyle === 'units' && style === 'equal') {
            rows.forEach(function (row) {
                var input = row.querySelector('[data-stepper-input]');
                var check = row.querySelector('[data-some-check]');
                var value = parseInt(input ? input.value : '0', 10);
                if (check) {
                    check.checked = !isNaN(value) && value > 0;
                }
            });
        }
        lastShareStyle = style;
    }

    rows.forEach(function (row) {
        var minus = row.querySelector('[data-stepper-minus]');
        var plus = row.querySelector('[data-stepper-plus]');
        var input = row.querySelector('[data-stepper-input]');
        if (minus) {
            minus.addEventListener('click', function () {
                var value = parseInt(input ? input.value : '0', 10) || 0;
                if (value <= 0) {
                    return;
                }
                setStepperValue(row, value - 1);
                render();
                requestPreview();
            });
        }
        if (plus) {
            plus.addEventListener('click', function () {
                var value = parseInt(input ? input.value : '0', 10) || 0;
                var sum = stepperSum();
                if (sum >= totalUnits || value >= totalUnits) {
                    render();
                    return;
                }
                setStepperValue(row, value + 1);
                render();
                requestPreview();
            });
        }
    });

    modeInputs.forEach(function (input) {
        input.addEventListener('change', function () {
            var nextMode = readMode();
            if (nextMode === 'some' && totalUnits > 1) {
                for (var i = 0; i < styleInputs.length; i++) {
                    if (styleInputs[i].value === 'equal') {
                        styleInputs[i].checked = true;
                        break;
                    }
                }
            }
            if (nextMode === 'some' && !initiallySplit) {
                rows.forEach(function (row) {
                    var check = row.querySelector('[data-some-check]');
                    if (check) {
                        check.checked = true;
                    }
                });
                initiallySplit = true;
            }
            lastShareStyle = readShareStyle();
            render();
            requestPreview();
        });
    });

    styleInputs.forEach(function (input) {
        input.addEventListener('change', function () {
            syncStyleState();
            render();
            requestPreview();
        });
    });

    var choiceInputs = form.querySelectorAll('[data-one-input], [data-some-check]');
    for (var i = 0; i < choiceInputs.length; i++) {
        choiceInputs[i].addEventListener('change', function () {
            render();
            requestPreview();
        });
    }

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

    render();
    requestPreview();
    window.addEventListener('pageshow', render);
})();
