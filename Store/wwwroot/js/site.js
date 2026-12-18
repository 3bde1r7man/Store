document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll(".product-image-input").forEach(input => {
        input.addEventListener("change", () => {
            const form = input.closest("form");
            const preview = form?.querySelector(".image-preview-wrap");
            const image = preview?.querySelector(".image-preview");
            const fileName = preview?.querySelector(".image-preview-name");
            const file = input.files?.[0];
            if (!preview || !image || !fileName) {
                return;
            }

            if (!file) {
                image.removeAttribute("src");
                preview.hidden = true;
                return;
            }

            if (image.dataset.previewUrl) {
                URL.revokeObjectURL(image.dataset.previewUrl);
            }
            image.dataset.previewUrl = URL.createObjectURL(file);
            image.src = image.dataset.previewUrl;
            fileName.textContent = file.name;
            preview.hidden = false;
            const removeImage = form.querySelector(".remove-product-image");
            if (removeImage) {
                removeImage.checked = false;
            }
        });
    });
});

function onSearch() {
    const input = document.querySelector("#searchTerm");
    const field = document.querySelector("#searchBy");
    const table = document.querySelector("#ordersTable");
    if (!input || !field || !table) {
        return;
    }

    const query = input.value.trim().toLocaleUpperCase();
    const selector = field.value === "Status" ? ".status" : ".username";
    table.querySelectorAll("tbody tr").forEach(row => {
        const value = row.querySelector(selector)?.textContent?.toLocaleUpperCase() ?? "";
        row.hidden = !value.includes(query);
    });
}