(function () {
    var openButton = document.getElementById('finalize-open');
    var dialog = document.getElementById('finalize-dialog');
    var cancelButton = document.querySelector('[data-finalize-cancel]');
    if (!openButton || !dialog || !cancelButton) {
        return;
    }

    if (typeof dialog.showModal !== 'function') {
        return;
    }

    try {
        openButton.setAttribute('type', 'button');
        openButton.addEventListener('click', function () {
            dialog.showModal();
        });

        cancelButton.addEventListener('click', function () {
            dialog.close();
        });
    } catch (e) {
        openButton.setAttribute('type', 'submit');
    }
})();
