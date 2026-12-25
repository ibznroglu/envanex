// Loaded once, by App.razor: a script that a layout brings in does not run when enhanced navigation
// is what brought the layout.

// Enhanced navigation keeps the layout's elements, so without this an open menu would stay open over
// the page that it led to.
Blazor.addEventListener("enhancedload", () => {
    const menu = document.getElementById("main-menu");

    if (menu?.matches(":popover-open")) {
        menu.hidePopover();
    }
});
