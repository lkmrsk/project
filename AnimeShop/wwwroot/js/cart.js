for (const form of document.querySelectorAll("[data-cart-quantity]")) {
    const quantity = form.elements.namedItem("Quantity");
    let timer;
    let saving = false;
    const save = () => {
        clearTimeout(timer);
        if (!saving && quantity.validity.valid && quantity.value !== quantity.defaultValue) {
            saving = true;
            form.requestSubmit();
        }
    };
    quantity.addEventListener("input", () => {
        clearTimeout(timer);
        timer = setTimeout(save, 600);
    });
    quantity.addEventListener("change", save);
    form.addEventListener("submit", () => clearTimeout(timer));
}
