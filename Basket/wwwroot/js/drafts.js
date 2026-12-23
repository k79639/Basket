(function () {
    var dateInput = document.querySelector('input[type="date"][data-default-date]');
    if (dateInput) {
        var now = new Date();
        var year = now.getFullYear();
        var month = String(now.getMonth() + 1).padStart(2, '0');
        var day = String(now.getDate()).padStart(2, '0');
        dateInput.value = year + '-' + month + '-' + day;
    }

    var draftDialog = document.getElementById('delete-draft-dialog');
    var draftOpen = document.querySelector('[data-delete-draft-open]');
    var draftCancel = document.querySelector('[data-delete-draft-cancel]');
    if (draftDialog && draftOpen && draftCancel) {
        draftOpen.addEventListener('click', function () {
            if (typeof draftDialog.showModal === 'function') {
                draftDialog.showModal();
            }
        });

        draftCancel.addEventListener('click', function () {
            draftDialog.close();
        });
    }

    var itemDialog = document.getElementById('delete-item-dialog');
    var itemOpen = document.querySelector('[data-delete-item-open]');
    var itemCancel = document.querySelector('[data-delete-item-cancel]');
    if (itemDialog && itemOpen && itemCancel) {
        itemOpen.addEventListener('click', function () {
            if (typeof itemDialog.showModal === 'function') {
                itemDialog.showModal();
            }
        });

        itemCancel.addEventListener('click', function () {
            itemDialog.close();
        });
    }
})();
