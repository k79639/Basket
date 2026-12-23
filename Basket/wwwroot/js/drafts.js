(function () {
    var dateInput = document.querySelector('input[type="date"][data-default-date]');
    if (dateInput) {
        var now = new Date();
        var year = now.getFullYear();
        var month = String(now.getMonth() + 1).padStart(2, '0');
        var day = String(now.getDate()).padStart(2, '0');
        dateInput.value = year + '-' + month + '-' + day;
    }

    var dialog = document.getElementById('delete-draft-dialog');
    var openButton = document.querySelector('[data-delete-draft-open]');
    var cancelButton = document.querySelector('[data-delete-draft-cancel]');
    if (!dialog || !openButton || !cancelButton) {
        return;
    }

    openButton.addEventListener('click', function () {
        if (typeof dialog.showModal === 'function') {
            dialog.showModal();
        }
    });

    cancelButton.addEventListener('click', function () {
        dialog.close();
    });
})();
