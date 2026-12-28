
(() => {
    /** @type {HTMLInputElement|null} */
    const amountInput = document.getElementById("amount");

    /** @type {HTMLSelectElement|null} */
    const methodSelect = document.getElementById("method");

    /** @type {HTMLElement|null} */
    const invoiceOption = document.getElementById("invoiceOption");

    /** @type {HTMLInputElement|null} */
    const invoiceCheckbox = document.getElementById("invoiceIssued");

    /** @type {HTMLElement|null} */
    const extraAmount = document.getElementById("extraAmount");

    /** @type {HTMLElement|null} */
    const grossAmount = document.getElementById("grossAmount");

    if (
        !amountInput ||
        !methodSelect ||
        !invoiceOption ||
        !invoiceCheckbox ||
        !extraAmount ||
        !grossAmount
    ) {
        return;
    }

    function parseAmount(value) {
        const normalized = value.trim().replace(",", ".");

        if (!/^\d{1,7}(\.\d{1,2})?$/.test(normalized)) {
            return 0;
        }

        return Number(normalized) || 0;
    }

    function formatMoney(value) {
        return value.toLocaleString("tr-TR", {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        }) + " ₺";
    }

    function updatePaymentCalculation() {
        const base = parseAmount(amountInput.value);
        const selectedMethod = methodSelect.value;

        invoiceOption.style.display =
            selectedMethod === "Nakit" ? "block" : "none";

        if (selectedMethod !== "Nakit") {
            invoiceCheckbox.checked = false;
        }

        const applyExtra =
            selectedMethod === "Kredi Kartı" ||
            (selectedMethod === "Nakit" && invoiceCheckbox.checked);

        const extra = applyExtra
            ? Math.round((base * 0.20 + Number.EPSILON) * 100) / 100
            : 0;

        extraAmount.textContent = formatMoney(extra);
        grossAmount.textContent = formatMoney(base + extra);
    }

    amountInput.addEventListener("input", updatePaymentCalculation);
    methodSelect.addEventListener("change", updatePaymentCalculation);
    invoiceCheckbox.addEventListener("change", updatePaymentCalculation);

    updatePaymentCalculation();
})();
