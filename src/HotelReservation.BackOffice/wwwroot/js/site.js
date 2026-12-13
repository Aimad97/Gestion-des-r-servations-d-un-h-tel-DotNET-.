// Demande une confirmation avant les actions sensibles (annulation, suppression...).
document.addEventListener('submit', function (evenement) {
    var formulaire = evenement.target;
    var message = formulaire.getAttribute('data-confirmer');
    if (message && !window.confirm(message)) {
        evenement.preventDefault();
    }
});
