// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

//Loading Page

    document.querySelector("form").addEventListener("submit", function () {
        const button = document.getElementById("signupButton");
        button.disabled = true;
        button.textContent = "Taking you to email verification…";
    });


// Register Form Validation

(() => {
    const form = document.getElementById("signupForm");
    const loading = document.getElementById("signupLoading");
    const loginLink = document.getElementById("signupLoginLink");

    if (!form) return;

    const password = form.querySelector('[name="Password"]');
    const confirmPassword = form.querySelector('[name="ConfirmPassword"]');

    // Fields that should be checked for blank/null values
    const fields = Array.from(form.querySelectorAll("input, select, textarea"))
        .filter(el => !["hidden", "submit", "button", "checkbox", "radio"].includes(el.type));

    const getLabel = field => {
        const label = field.id
            ? form.querySelector(`label[for="${field.id}"]`)
            : null;
        const text = label?.textContent.trim()
            || field.getAttribute("placeholder")
            || field.name
            || "This field";
        return text.replace(/[*:]/g, "").trim();
    };

    const validateField = field => {
        // 1. Blank / whitespace-only check
        if (field.value.trim() === "") {
            field.setCustomValidity(`${getLabel(field)} is required.`);
            return;
        }

        // 2. Password match check (only on the confirm field)
        if (field === confirmPassword && password) {
            field.setCustomValidity(
                password.value === confirmPassword.value
                    ? ""
                    : "Passwords do not match."
            );
            return;
        }

        field.setCustomValidity("");
    };

    const validateAll = () => fields.forEach(validateField);

    // Re-validate as the user types so errors clear immediately
    fields.forEach(field => field.addEventListener("input", () => {
        validateField(field);

        // Changing the password can fix or break the confirm field
        if (field === password && confirmPassword) {
            validateField(confirmPassword);
        }
    }));

    form.addEventListener("submit", event => {
        validateAll();

        if (!form.checkValidity()) {
            event.preventDefault();
            form.reportValidity();
            return;
        }

        form.hidden = true;
        if (loginLink) loginLink.hidden = true;
        if (loading) loading.hidden = false;
    });
})();