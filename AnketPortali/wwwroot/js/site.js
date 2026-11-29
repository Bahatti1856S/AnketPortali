// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuration this project to bundle and minify static web assets.

// Write your JavaScript code.

// Metis teması sidebar aç/kapat
$(document).ready(function () {
    var wrapper = $("#admin-wrapper");
    var sidebar = $("#admin-sidebar");
    var backdrop = $(".sidebar-backdrop");

    if (wrapper.length == 0) {
        return;
    }

    // Aktif menü
    var path = window.location.pathname.toLowerCase();
    if (path == "/") {
        $(".sidebar-nav .nav-link").first().addClass("active");
    }
    var activeLength = 0;
    $(".sidebar-nav .nav-link").each(function () {
        var href = ($(this).attr("href") || "").toLowerCase();
        if (href != "/" && path.indexOf(href) == 0 && href.length > activeLength) {
            $(".sidebar-nav .nav-link").removeClass("active");
            $(this).addClass("active");
            activeLength = href.length;
        }
    });

    // Masaüstünde kapalı/açık durumu hatırla
    if (window.innerWidth >= 992 && localStorage.getItem("sidebar-collapsed") == "true") {
        wrapper.addClass("sidebar-collapsed");
    }

    $("[data-sidebar-toggle]").click(function () {
        if (window.innerWidth < 992) {
            sidebar.toggleClass("show");
            backdrop.toggleClass("show");
        }
        else {
            wrapper.toggleClass("sidebar-collapsed");
            localStorage.setItem("sidebar-collapsed", wrapper.hasClass("sidebar-collapsed"));
        }
    });

    backdrop.click(function () {
        sidebar.removeClass("show");
        backdrop.removeClass("show");
    });
});
