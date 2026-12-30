export function setSearchPlaceholder(gridId, placeholder) {
    const input = document.getElementById(gridId + "_searchbar")
        || document.querySelector("#" + gridId + " .e-search input")
        || document.querySelector("#" + gridId + " .e-toolbar .e-input");
    if (input)
        input.setAttribute("placeholder", placeholder);
}
