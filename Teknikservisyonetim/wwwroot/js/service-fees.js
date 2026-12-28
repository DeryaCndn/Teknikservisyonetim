
document.addEventListener("DOMContentLoaded", function () {
    const editButton = document.getElementById("editFeesButton");
    const feeForm = document.getElementById("feeEditForm");
    const actions = document.getElementById("feeEditActions");
    const laborInput = document.getElementById("laborFee");
    const partsInput = document.getElementById("partsFee");
    const cancelButton = document.getElementById("cancelFeeEdit");
    const hint = document.getElementById("feeHint");

    if (!editButton || !feeForm || !actions || !laborInput || !partsInput || !cancelButton) {
        return;
    }

    let originalLabor = laborInput.value;
    let originalParts = partsInput.value;

    function setEditMode(enabled) {
        laborInput.readOnly = !enabled;
        partsInput.readOnly = !enabled;

        actions.style.display = enabled ? "flex" : "none";
        editButton.style.display = enabled ? "none" : "inline-flex";

        if (hint) {
            hint.style.display = enabled ? "none" : "";
        }

        if (enabled) {
            originalLabor = laborInput.value;
            originalParts = partsInput.value;
            laborInput.focus();
        }
    }

    editButton.addEventListener("click", function () {
        setEditMode(true);
    });

    cancelButton.addEventListener("click", function () {
        laborInput.value = originalLabor;
        partsInput.value = originalParts;
        setEditMode(false);
    });
});
