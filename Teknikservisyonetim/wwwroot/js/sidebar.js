const sidebarToggle = document.getElementById("sidebarToggle");

sidebarToggle.addEventListener("click", function () {
    document.body.classList.toggle("sidebar-collapsed");

    localStorage.setItem(
        "sidebarCollapsed",
        document.body.classList.contains("sidebar-collapsed")
    );
});

// Sayfa açıldığında önceki menü durumunu koru
if (localStorage.getItem("sidebarCollapsed") === "true") {
    document.body.classList.add("sidebar-collapsed");
}