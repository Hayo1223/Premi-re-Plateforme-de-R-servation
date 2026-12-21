const $ = (id) => document.getElementById(id);

let token = sessionStorage.getItem("token");
let emailConnecte = sessionStorage.getItem("email");
let roles = JSON.parse(sessionStorage.getItem("roles") || "[]");


async function api(url, options = {}) {
  const entetes = { "Content-Type": "application/json" };
  if (token) entetes["Authorization"] = "Bearer " + token;

  const reponse = await fetch(url, { ...options, headers: entetes });
  const texte = await reponse.text();
  let donnees = null;
  if (texte) {
    try { donnees = JSON.parse(texte); } catch { donnees = null; }
  }

  if (reponse.status === 401 && token) deconnecter(); 
  return { ok: reponse.ok, statut: reponse.status, donnees };
}


function messageErreur(r) {
  const d = r.donnees;
  if (d && d.errors) return Object.values(d.errors).flat().join(" ");
  if (d && d.detail) return d.detail;
  if (d && d.title) return d.title;
  return "Erreur " + r.statut;
}

function afficher(idMessage, message, succes) {
  const p = $(idMessage);
  p.textContent = message;
  p.className = succes ? "ok" : "erreur";
}

function formaterDate(iso) {
  return new Date(iso).toLocaleString("fr-FR", { dateStyle: "short", timeStyle: "short" });
}

function libelleStatut(statut) {
  if (statut === "Confirmee") return "Confirmée";
  if (statut === "Annulee") return "Annulée";
  return "En attente";
}


function lireDates(idDebut, idFin) {
  const debut = $(idDebut).value;
  const fin = $(idFin).value;
  if (!debut || !fin) return null;
  return { debut: new Date(debut).toISOString(), fin: new Date(fin).toISOString() };
}

function ajouterLigne(ul, texte, boutons) {
  const li = document.createElement("li");
  li.textContent = texte + " ";
  for (const b of boutons || []) {
    li.appendChild(b);
  }
  ul.appendChild(li);
}

function creerBouton(texte, action) {
  const bouton = document.createElement("button");
  bouton.textContent = texte;
  bouton.addEventListener("click", action);
  return bouton;
}



async function authentifier(chemin) {
  $("msg-auth").textContent = "";
  const r = await api("/api/auth/" + chemin, {
    method: "POST",
    body: JSON.stringify({ email: $("email").value.trim(), password: $("motdepasse").value })
  });
  if (!r.ok) { $("msg-auth").textContent = messageErreur(r); return; }

  token = r.donnees.token;
  emailConnecte = r.donnees.email;
  roles = r.donnees.roles;
  sessionStorage.setItem("token", token);
  sessionStorage.setItem("email", emailConnecte);
  sessionStorage.setItem("roles", JSON.stringify(roles));
  await afficherApp();
}

function deconnecter() {
  token = null;
  emailConnecte = null;
  roles = [];
  sessionStorage.clear();
  $("zone-app").classList.add("cache");
  $("zone-connexion").classList.remove("cache");
}

async function afficherApp() {
  $("zone-connexion").classList.add("cache");
  $("zone-app").classList.remove("cache");
  $("utilisateur").textContent = emailConnecte;

  const estAdmin = roles.includes("Admin");
  $("role").textContent = estAdmin ? "Administrateur" : "Client";
  $("vue-admin").classList.toggle("cache", !estAdmin);
  $("vue-client").classList.toggle("cache", estAdmin);

  await chargerSalles();
  if (estAdmin) {
    await rafraichirAdmin();
  } else {
    await rafraichirClient();
  }
}



async function chargerSalles() {
  const r = await api("/api/ressources");
  const salles = r.ok ? r.donnees : [];

  const filtre = $("filtre-salle");
  const choixAdmin = $("admin-salle");
  filtre.replaceChildren();
  choixAdmin.replaceChildren();

  const toutes = document.createElement("option");
  toutes.value = "";
  toutes.textContent = "Toutes les salles";
  filtre.appendChild(toutes);

  for (const s of salles) {
    const texte = s.nom + " (" + s.capacite + " places)";

    const o1 = document.createElement("option");
    o1.value = s.id;
    o1.textContent = texte;
    filtre.appendChild(o1);

    const o2 = document.createElement("option");
    o2.value = s.id;
    o2.textContent = texte;
    choixAdmin.appendChild(o2);
  }
}



async function rafraichirClient() {
  await chargerCreneauxClient();
  await chargerReservationsClient();
}

async function chargerCreneauxClient() {
  let url = "/api/creneaux?disponiblesSeulement=true";
  const salle = $("filtre-salle").value;
  if (salle) url += "&ressourceId=" + salle;

  const r = await api(url);
  const ul = $("liste-creneaux");
  ul.replaceChildren();
  if (!r.ok) return;

  if (r.donnees.length === 0) {
    ajouterLigne(ul, "Aucun créneau disponible pour le moment.");
    return;
  }

  for (const c of r.donnees) {
    ajouterLigne(
      ul,
      c.nomRessource + " : " + formaterDate(c.debut) + " → " + formaterDate(c.fin),
      [creerBouton("Réserver", () => reserver(c.id))]
    );
  }
}

async function reserver(creneauId) {
  const nom = $("nom").value.trim();
  if (!nom) { afficher("msg-resa", "Renseignez votre nom avant de réserver.", false); return; }

  const r = await api("/api/reservations", {
    method: "POST",
    body: JSON.stringify({ creneauId: creneauId, nomClient: nom })
  });

  if (!r.ok) {
    afficher("msg-resa", messageErreur(r), false);
    await chargerCreneauxClient();   
    return;
  }

  afficher("msg-resa", "Réservation confirmée !", true);
  await rafraichirClient();
}

async function chargerReservationsClient() {
  const r = await api("/api/reservations/mes-reservations");
  const ul = $("liste-resa");
  ul.replaceChildren();
  if (!r.ok) return;

  if (r.donnees.length === 0) {
    ajouterLigne(ul, "Vous n'avez aucune réservation.");
    return;
  }

  for (const resa of r.donnees) {
    const boutons = [];
    if (resa.statut !== "Annulee") {
      boutons.push(creerBouton("Annuler", () => annulerReservation(resa.id, "msg-resa", rafraichirClient)));
    }
    ajouterLigne(
      ul,
      resa.nomRessource + " : " + formaterDate(resa.debut) + " → " + formaterDate(resa.fin)
        + " (" + libelleStatut(resa.statut) + ")",
      boutons
    );
  }
}

async function annulerReservation(id, idMessage, rechargement) {
  const r = await api("/api/reservations/" + id + "/annuler", { method: "POST" });
  if (!r.ok) { afficher(idMessage, messageErreur(r), false); return; }
  await rechargement();
}



async function rafraichirAdmin() {
  await chargerCreneauxAdmin();
  await chargerReservationsAdmin();
}

async function creerSalle() {
  const r = await api("/api/ressources", {
    method: "POST",
    body: JSON.stringify({
      nom: $("admin-nom").value.trim(),
      description: $("admin-description").value.trim() || null,
      capacite: Number($("admin-capacite").value)
    })
  });
  if (!r.ok) { afficher("msg-salle", messageErreur(r), false); return; }

  afficher("msg-salle", "Salle créée.", true);
  $("admin-nom").value = "";
  $("admin-description").value = "";
  $("admin-capacite").value = "";
  await chargerSalles();
}

async function publierCreneau() {
  const dates = lireDates("admin-debut", "admin-fin");
  const salleId = Number($("admin-salle").value);
  if (!dates || !salleId) {
    afficher("msg-creneau", "Choisissez une salle, un début et une fin.", false);
    return;
  }

  const r = await api("/api/creneaux", {
    method: "POST",
    body: JSON.stringify({ ressourceId: salleId, debut: dates.debut, fin: dates.fin })
  });
  if (!r.ok) { afficher("msg-creneau", messageErreur(r), false); return; }

  afficher("msg-creneau", "Créneau publié.", true);
  await chargerCreneauxAdmin();
}

async function chargerCreneauxAdmin() {
  const r = await api("/api/creneaux");
  const ul = $("admin-liste-creneaux");
  ul.replaceChildren();
  if (!r.ok) return;

  if (r.donnees.length === 0) {
    ajouterLigne(ul, "Aucun créneau publié.");
    return;
  }

  for (const c of r.donnees) {
    const boutons = [];
    if (c.disponible) {
      boutons.push(creerBouton("Supprimer", () => supprimerCreneau(c.id)));
    }
    ajouterLigne(
      ul,
      c.nomRessource + " : " + formaterDate(c.debut) + " → " + formaterDate(c.fin)
        + " (" + (c.disponible ? "Disponible" : "Réservé") + ")",
      boutons
    );
  }
}

async function supprimerCreneau(id) {
  const r = await api("/api/creneaux/" + id, { method: "DELETE" });
  if (!r.ok) { afficher("msg-creneau", messageErreur(r), false); return; }
  await chargerCreneauxAdmin();
}

async function chargerReservationsAdmin() {
  const r = await api("/api/reservations");
  const ul = $("admin-liste-resa");
  ul.replaceChildren();
  if (!r.ok) return;

  if (r.donnees.length === 0) {
    ajouterLigne(ul, "Aucune réservation.");
    return;
  }

  for (const resa of r.donnees) {
    const boutons = [];
    if (resa.statut !== "Annulee") {
      boutons.push(creerBouton("Annuler", () => annulerReservation(resa.id, "msg-admin-resa", rafraichirAdmin)));
    }
    ajouterLigne(
      ul,
      resa.nomClient + " (" + resa.emailClient + ") : " + resa.nomRessource + ", "
        + formaterDate(resa.debut) + " → " + formaterDate(resa.fin)
        + " (" + libelleStatut(resa.statut) + ")",
      boutons
    );
  }
}



$("btn-connexion").addEventListener("click", () => authentifier("connexion"));
$("btn-inscription").addEventListener("click", () => authentifier("inscription"));
$("btn-deconnexion").addEventListener("click", deconnecter);
$("filtre-salle").addEventListener("change", chargerCreneauxClient);
$("btn-creer-salle").addEventListener("click", creerSalle);
$("btn-publier").addEventListener("click", publierCreneau);

if (token) afficherApp();