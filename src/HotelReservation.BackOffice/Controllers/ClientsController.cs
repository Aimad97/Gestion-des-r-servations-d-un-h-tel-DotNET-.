using System.Security.Cryptography;
using HotelReservation.BackOffice.Infrastructure;
using HotelReservation.BackOffice.Models;
using HotelReservation.Data.Entities;
using HotelReservation.Data.Enums;
using HotelReservation.Services.Exceptions;
using HotelReservation.Services.Implementations;
using HotelReservation.Services.Interfaces;
using HotelReservation.Services.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BackOffice.Controllers;

public class ClientsController(
    IClientService clients,
    IReservationService reservations,
    IExportExcelService exports,
    TimeProvider horloge) : ControleurBase
{
    public async Task<IActionResult> Index(string? recherche)
    {
        var nombreParClient = (await reservations.ListerReservationsAsync())
            .GroupBy(r => r.ClientId)
            .ToDictionary(g => g.Key, g => g.Count());
        var lignes = (await clients.ListerClientsAsync(recherche))
            .Select(c => new LigneClient(c, nombreParClient.GetValueOrDefault(c.Id)))
            .ToList();
        ViewData["Recherche"] = recherche;
        return View(lignes);
    }

    public async Task<IActionResult> Exporter()
        => File(await exports.ExporterClientsAsync(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"clients-{horloge.GetLocalNow():yyyy-MM-dd}.xlsx");

    public async Task<IActionResult> Details(int id)
    {
        var client = await clients.ObtenirClientAsync(id) ?? throw new EntiteIntrouvableException("Client", id);
        var reservations = (await clients.ConsulterReservationsAsync(id))
            .Select(r => new LigneReservation(r,
                CalculSejour.CalculerPrixTotal(r),
                r.Paiements.Where(p => p.Statut == StatutPaiement.Paye).Sum(p => p.Montant)))
            .ToList();
        return View(new ClientDetailsViewModel { Client = client, Reservations = reservations });
    }

    [HttpGet]
    public IActionResult Creer() => View("Formulaire", new ClientFormulaire());

    /// <summary>
    /// Création d'un client au guichet. Un mot de passe provisoire est généré : il est affiché une seule fois
    /// pour que le client puisse se connecter au site et le changer.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Creer(ClientFormulaire modele)
    {
        var motDePasse = GenererMotDePasseProvisoire();
        Client? client = null;
        if (ModelState.IsValid && await EssayerAsync(async () => client = await clients.CreerCompteAsync(
                new InscriptionClient(modele.Nom, modele.Prenom, modele.Email, modele.Telephone, motDePasse))))
        {
            Succes($"Client {client!.Prenom} {client.Nom} créé. Mot de passe provisoire pour le site : {motDePasse}");
            return RedirectToAction(nameof(Details), new { id = client.Id });
        }
        return View("Formulaire", modele);
    }

    [HttpGet]
    public async Task<IActionResult> Modifier(int id)
    {
        var client = await clients.ObtenirClientAsync(id) ?? throw new EntiteIntrouvableException("Client", id);
        return View("Formulaire", ClientFormulaire.Depuis(client));
    }

    [HttpPost]
    public async Task<IActionResult> Modifier(int id, ClientFormulaire modele)
    {
        modele.Id = id;
        if (ModelState.IsValid && await EssayerAsync(() => clients.ModifierProfilAsync(id, modele.Nom, modele.Prenom, modele.Email, modele.Telephone)))
        {
            Succes("Les informations du client ont été modifiées.");
            return RedirectToAction(nameof(Details), new { id });
        }
        return View("Formulaire", modele);
    }

    [Authorize(Policy = Securite.Administrateur)]
    [HttpPost]
    public async Task<IActionResult> Supprimer(int id)
    {
        await clients.SupprimerClientAsync(id);
        Succes("Le client a été supprimé.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>10 caractères sans caractères ambigus, avec au moins une lettre et un chiffre.</summary>
    private static string GenererMotDePasseProvisoire()
    {
        const string lettres = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
        const string chiffres = "23456789";
        var caracteres = RandomNumberGenerator.GetItems<char>(lettres + chiffres, 8).ToList();
        caracteres.Add(RandomNumberGenerator.GetItems<char>(lettres, 1)[0]);
        caracteres.Add(RandomNumberGenerator.GetItems<char>(chiffres, 1)[0]);
        return new string(caracteres.ToArray());
    }
}
