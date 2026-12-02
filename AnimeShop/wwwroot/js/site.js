for (const shelf of document.querySelectorAll("[data-shelf]")) {
    const rail = shelf.querySelector(".sua-shelf");
    const controls = shelf.querySelector("[data-shelf-controls]");
    if (!rail || !controls) continue;

    const previous = controls.querySelector("[data-shelf-previous]");
    const next = controls.querySelector("[data-shelf-next]");
    const motion = window.matchMedia("(prefers-reduced-motion: reduce)");
    const update = () => {
        controls.hidden = rail.scrollWidth <= rail.clientWidth + 1;
        previous.disabled = rail.scrollLeft <= 1;
        next.disabled = rail.scrollLeft + rail.clientWidth >= rail.scrollWidth - 1;
    };
    const move = direction => rail.scrollBy({
        left: rail.clientWidth * direction,
        behavior: motion.matches ? "instant" : "smooth"
    });
    previous.addEventListener("click", () => move(-1));
    next.addEventListener("click", () => move(1));
    rail.addEventListener("scroll", update, { passive: true });
    new ResizeObserver(update).observe(rail);
    update();
}

for (const image of document.querySelectorAll(".sua-cover img")) {
    const showFallback = () => { image.hidden = true; };
    image.addEventListener("error", showFallback, { once: true });
    if (image.complete && image.naturalWidth === 0) showFallback();
}
