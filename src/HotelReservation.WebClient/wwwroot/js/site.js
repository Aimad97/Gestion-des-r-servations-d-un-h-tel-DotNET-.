// Animations du site client (Hôtel Les Jardins).
// 1. Les blocs apparaissent quand on les fait défiler à l'écran (IntersectionObserver).
// 2. Les chiffres du bandeau d'accueil comptent de 0 jusqu'à leur valeur.
// 3. L'en-tête devient plus fin quand on descend dans la page.

document.addEventListener("DOMContentLoaded", () => {
    const calme = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    // 1. Apparition au défilement
    const selecteurs = ".atout, .titre-section, .riad .photo, .riad .services, .carte-type, .etape, .appel, .offre, .ligne-reservation, .page-titre + .row > div";
    const blocs = document.querySelectorAll(selecteurs);
    if (!calme && "IntersectionObserver" in window) {
        const observateur = new IntersectionObserver((entrees) => {
            entrees.forEach((entree) => {
                if (entree.isIntersecting) {
                    entree.target.classList.add("visible");
                    observateur.unobserve(entree.target); // une seule fois
                }
            });
        }, { threshold: 0.15 });

        blocs.forEach((bloc) => {
            // Petit décalage entre les éléments voisins (effet « en cascade »)
            const voisins = Array.from(bloc.parentElement.parentElement.querySelectorAll(selecteurs));
            const rang = Math.max(0, voisins.indexOf(bloc)) % 4;
            bloc.style.setProperty("--delai", (rang * 0.1) + "s");
            bloc.classList.add("apparition");
            observateur.observe(bloc);
        });
    }

    // 2. Compteurs : « 450 DH » s'affiche 0 DH → 450 DH en 1,2 seconde
    document.querySelectorAll(".chiffres .valeur").forEach((element) => {
        const texte = element.textContent.trim();
        const morceaux = texte.match(/^(\d(?:[\d\s\u00a0\u202f]*\d)?)(.*)$/); // ex. « 1 100 » + « DH »
        if (!morceaux || calme) return;
        const cible = parseInt(morceaux[1].replace(/\D/g, ""), 10);
        const suite = morceaux[2];
        const debut = performance.now();
        const duree = 1200;
        const etape = (maintenant) => {
            const avancement = Math.min(1, (maintenant - debut) / duree);
            const adouci = 1 - Math.pow(1 - avancement, 3); // ralentit à la fin
            element.textContent = Math.round(cible * adouci).toLocaleString("fr-FR").replace(/\u202f/g, "\u00a0") + suite;
            if (avancement < 1) requestAnimationFrame(etape);
        };
        element.textContent = "0" + suite;
        setTimeout(() => requestAnimationFrame(etape), 500);
    });

    // 3. En-tête qui se réduit au défilement
    const entete = document.querySelector(".entete");
    const surDefilement = () => entete && entete.classList.toggle("reduit", window.scrollY > 30);
    window.addEventListener("scroll", surDefilement, { passive: true });
    surDefilement();
});
