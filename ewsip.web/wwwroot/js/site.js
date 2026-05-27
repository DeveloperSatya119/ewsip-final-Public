// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

document.addEventListener("DOMContentLoaded", () => {
    if (window.toastr) {
        toastr.options = {
            closeButton: true,
            progressBar: true,
            positionClass: "toast-top-right",
            timeOut: "3500"
        };
        if (window.ewsipToasts?.success) toastr.success(window.ewsipToasts.success);
        if (window.ewsipToasts?.error) toastr.error(window.ewsipToasts.error);
    }

    const showToastAlert = (message) => {
        if (window.toastr) {
            toastr.error(message);
            return;
        }

        if (!window.bootstrap) {
            alert(message);
            return;
        }
    };

    const getFieldName = (field) => {
        const label = field.id ? document.querySelector(`label[for="${field.id}"]`) : null;
        return label?.textContent?.trim() || field.getAttribute("name") || "Required field";
    };

    document.querySelectorAll("form[method='post']").forEach((form) => {
        form.addEventListener("submit", (event) => {
            if (form.dataset.cancelConfirm && !window.confirm(form.dataset.cancelConfirm)) {
                event.preventDefault();
                return;
            }

            const blankFields = [];
            const requiredFields = form.querySelectorAll("input[data-val-required], select[data-val-required], textarea[data-val-required]");

            requiredFields.forEach((field) => {
                if (field.disabled || field.type === "hidden") return;
                if (field.dataset.optionalFile === "true") return;
                if (field.closest(".d-none")) return;

                const isBlank = field.type === "file"
                    ? field.files.length === 0
                    : field.value.trim() === "";

                field.classList.toggle("is-invalid", isBlank);
                if (isBlank) blankFields.push(getFieldName(field));
            });

            if (blankFields.length === 0) return;

            event.preventDefault();
            const fieldList = blankFields.slice(0, 3).join(", ");
            const suffix = blankFields.length > 3 ? ` and ${blankFields.length - 3} more` : "";
            showToastAlert(`Please fill required fields: ${fieldList}${suffix}.`);
        });
    });

    document.querySelectorAll("[data-product-card]").forEach((card) => {
        const openProductPage = () => {
            if (card.dataset.productUrl) window.location.href = card.dataset.productUrl;
        };

        card.addEventListener("click", (event) => {
            if (event.target.closest("form, button, a, input, select, textarea")) return;
            openProductPage();
        });

        card.addEventListener("keydown", (event) => {
            if (event.key !== "Enter" && event.key !== " ") return;
            event.preventDefault();
            openProductPage();
        });
    });

    const detailMainImage = document.querySelector("[data-detail-main-image]");
    document.querySelectorAll("[data-detail-thumbnail]").forEach((button, index) => {
        button.classList.toggle("active", index === 0);
        button.addEventListener("click", () => {
            if (detailMainImage) detailMainImage.src = button.dataset.detailThumbnail || "";
            document.querySelectorAll("[data-detail-thumbnail]").forEach((item) => item.classList.remove("active"));
            button.classList.add("active");
        });
    });

    const buyNowSizeInput = document.querySelector("[data-buy-now-size]");
    document.querySelectorAll(".size-card input[name='productSize']").forEach((input) => {
        input.addEventListener("change", () => {
            if (buyNowSizeInput) buyNowSizeInput.value = input.value;
        });
    });

    const sizeOptionsEditor = document.querySelector("[data-size-options]");
    const addSizeButton = document.querySelector("[data-add-size]");
    const sizeUnits = ["mg", "gram", "kg", "ml", "litre", "piece"];

    const renumberSizeRows = () => {
        if (!sizeOptionsEditor) return;
        sizeOptionsEditor.querySelectorAll("[data-size-row]").forEach((row, index) => {
            const valueInput = row.querySelector("[data-size-value]");
            const unitSelect = row.querySelector("[data-size-unit]");
            if (valueInput) valueInput.name = `SizeOptions[${index}].Value`;
            if (unitSelect) unitSelect.name = `SizeOptions[${index}].Unit`;
        });
    };

    const createSizeRow = (value = "", unit = "gram") => {
        const row = document.createElement("div");
        row.className = "product-size-row";
        row.dataset.sizeRow = "";

        const valueInput = document.createElement("input");
        valueInput.className = "form-control";
        valueInput.placeholder = "200";
        valueInput.value = value;
        valueInput.dataset.sizeValue = "";

        const unitSelect = document.createElement("select");
        unitSelect.className = "form-select";
        unitSelect.dataset.sizeUnit = "";
        sizeUnits.forEach((sizeUnit) => {
            const option = document.createElement("option");
            option.value = sizeUnit;
            option.textContent = sizeUnit;
            option.selected = sizeUnit === unit;
            unitSelect.appendChild(option);
        });

        const removeButton = document.createElement("button");
        removeButton.className = "btn btn-outline-danger";
        removeButton.type = "button";
        removeButton.textContent = "Remove";
        removeButton.dataset.removeSize = "";
        removeButton.addEventListener("click", () => {
            row.remove();
            renumberSizeRows();
        });

        row.append(valueInput, unitSelect, removeButton);
        return row;
    };

    if (sizeOptionsEditor) {
        sizeOptionsEditor.querySelectorAll("[data-remove-size]").forEach((button) => {
            button.addEventListener("click", () => {
                button.closest("[data-size-row]")?.remove();
                renumberSizeRows();
            });
        });

        sizeOptionsEditor.querySelectorAll("[data-size-row]").forEach((row) => {
            row.querySelector("input")?.setAttribute("data-size-value", "");
            row.querySelector("select")?.setAttribute("data-size-unit", "");
        });

        addSizeButton?.addEventListener("click", () => {
            sizeOptionsEditor.appendChild(createSizeRow());
            renumberSizeRows();
        });

        sizeOptionsEditor.closest("form")?.addEventListener("submit", renumberSizeRows);
        renumberSizeRows();
    }

    document.querySelectorAll("[data-row-url]").forEach((row) => {
        row.addEventListener("click", (event) => {
            if (event.target.closest("a, button, input, select, textarea, form")) return;
            window.location.href = row.dataset.rowUrl;
        });
    });

    const paymentStatusSelect = document.querySelector("[data-payment-status]");
    const refundFields = document.querySelectorAll("[data-refund-field]");
    const toggleRefundFields = () => {
        if (!paymentStatusSelect || refundFields.length === 0) return;
        const showRefundFields = paymentStatusSelect.value === "RefundPending" || paymentStatusSelect.value === "Refunded";
        refundFields.forEach((field) => {
            field.classList.toggle("d-none", !showRefundFields);
        });
    };

    paymentStatusSelect?.addEventListener("change", toggleRefundFields);
    toggleRefundFields();

    const savedAddressSelect = document.querySelector("[data-saved-address-select]");
    if (savedAddressSelect) {
        savedAddressSelect.addEventListener("change", () => {
            const option = savedAddressSelect.selectedOptions[0];
            if (!option || !option.value) return;

            const addressLine1Input = document.getElementById("AddressLine1");
            const addressLine2Input = document.getElementById("AddressLine2");
            const cityInput = document.getElementById("City");
            const stateInput = document.getElementById("State");
            const postalCodeInput = document.getElementById("PostalCode");

            if (addressLine1Input) addressLine1Input.value = option.dataset.addressLine1 || "";
            if (addressLine2Input) addressLine2Input.value = option.dataset.addressLine2 || "";
            if (cityInput) cityInput.value = option.dataset.city || "";
            if (stateInput) stateInput.value = option.dataset.state || "";
            if (postalCodeInput) postalCodeInput.value = option.dataset.postalCode || "";
        });
    }

    const postalInput = document.querySelector("[data-postal-lookup]");
    if (!postalInput) return;

    const cityInput = document.getElementById("City");
    const stateInput = document.getElementById("State");
    const status = document.querySelector("[data-postal-status]");

    const setStatus = (message, isError = false) => {
        if (!status) return;
        status.textContent = message;
        status.classList.toggle("text-danger", isError);
        status.classList.toggle("text-muted", !isError);
    };

    let lastLookup = "";

    const lookupPostalCode = async () => {
        const pincode = postalInput.value.trim();
        const normalizedPincode = pincode.replace(/\D/g, "");

        if (normalizedPincode.length !== 6 || normalizedPincode !== pincode) {
            setStatus("");
            return;
        }

        if (lastLookup === normalizedPincode) return;
        lastLookup = normalizedPincode;
        setStatus("Finding city and state...");

        try {
            const response = await fetch(`https://api.postalpincode.in/pincode/${normalizedPincode}`);
            if (!response.ok) throw new Error("Postal lookup failed.");

            const result = await response.json();
            const firstOffice = result?.[0]?.PostOffice?.[0];
            if (!firstOffice) {
                setStatus("Postal code not found. Enter city and state manually.");
                return;
            }

            if (cityInput) cityInput.value = firstOffice.District || firstOffice.Block || firstOffice.Name || "";
            if (stateInput) stateInput.value = firstOffice.State || "";
            setStatus("City and state filled.");
        } catch {
            setStatus("Lookup unavailable. Enter city and state manually.");
        }
    };

    postalInput.addEventListener("blur", lookupPostalCode);
    postalInput.addEventListener("input", () => {
        if (postalInput.value.trim().replace(/\D/g, "").length === 6) {
            lookupPostalCode();
        }
    });
});
