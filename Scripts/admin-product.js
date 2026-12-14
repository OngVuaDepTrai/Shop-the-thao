// Thêm / xóa dòng biến thể trên form sản phẩm (Admin)
document.addEventListener("DOMContentLoaded", function () {

    var tbody = document.getElementById("variantRows");
    var addButton = document.getElementById("addVariant");
    var template = document.getElementById("variantTemplate");

    if (!tbody || !addButton || !template) return;

    var counter = 0;

    addButton.addEventListener("click", function () {
        counter++;
        var key = "n" + Date.now() + counter;
        var html = template.innerHTML.replace(/__key__/g, key);
        tbody.insertAdjacentHTML("beforeend", html);

        var rows = tbody.querySelectorAll("tr");
        var input = rows[rows.length - 1].querySelector("input[type=text]");
        if (input) input.focus();
    });

    tbody.addEventListener("click", function (e) {
        var button = e.target.closest(".js-remove-variant");
        if (!button) return;

        if (button.getAttribute("data-existing") === "1" &&
            !confirm("Xóa biến thể này? Lịch sử kho của biến thể cũng sẽ bị xóa khi bấm Lưu.")) {
            return;
        }

        button.closest("tr").remove();
    });

});
