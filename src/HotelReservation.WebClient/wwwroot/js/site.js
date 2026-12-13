// animations du site

document.addEventListener("DOMContentLoaded", () => {

    // les blocs apparaissent quand on scroll
    const elements = document.querySelectorAll(".atout, .titre-section, .riad .photo, .riad .services, .carte-type, .etape, .appel, .offre, .ligne-reservation");

    const observer = new IntersectionObserver((entries) => {
        entries.forEach((entry) => {
            if (entry.isIntersecting) {
                entry.target.classList.add("visible");
                observer.unobserve(entry.target);
            }
        });
    }, { threshold: 0.15 });

    elements.forEach((el, i) => {
        el.style.setProperty("--delai", (i % 4) * 0.1 + "s");
        el.classList.add("apparition");
        observer.observe(el);
    });

    // compteur des chiffres sur l'accueil (ex: 0 -> 450 DH)
    document.querySelectorAll(".chiffres .valeur").forEach((el) => {
        const match = el.textContent.trim().match(/^(\d(?:[\d\s\u00a0\u202f]*\d)?)(.*)$/);
        if (!match) return;
        const fin = parseInt(match[1].replace(/\D/g, ""));
        const reste = match[2];
        let debut = null;

        function animer(t) {
            if (!debut) debut = t;
            const p = Math.min((t - debut) / 1200, 1);
            const valeur = Math.round(fin * (1 - Math.pow(1 - p, 3)));
            el.textContent = valeur.toLocaleString("fr-FR").replace(/\u202f/g, "\u00a0") + reste;
            if (p < 1) requestAnimationFrame(animer);
        }

        el.textContent = "0" + reste;
        setTimeout(() => requestAnimationFrame(animer), 500);
    });

    // le menu devient plus petit quand on descend
    const entete = document.querySelector(".entete");
    window.addEventListener("scroll", () => {
        entete.classList.toggle("reduit", window.scrollY > 30);
    });
});
