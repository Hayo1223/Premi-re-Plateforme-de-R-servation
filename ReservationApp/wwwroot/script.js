const $ = (id) => document.getElementById(id);

let token = sessionStorage.getItem("token");
let emailConnecte = sessionStorage.getItem("email");
let roles = JSON.parse(sessionStorage.getItem("roles") || "[]");
let modeInscription = false;
let salles = [];


async function api(url, options = {}) {
  const entetes = { "Content-Type": "application/json" };
  if (token) entetes["Authorization"] = "Bearer " + token;

  let reponse;
  try {
    reponse = await fetch(url, { ...options, headers: entetes });
  } catch {
    return { ok: false, statut: 0, donnees: null };   
  }

  const texte = await reponse.text();
  let donnees = null;
  if (texte) {
    try { donnees = JSON.parse(texte); } catch { donnees = null; }
  }

  if (reponse.status === 401 && token) {
    deconnecter();
    notifier("Votre session a expiré. Veuillez vous reconnecter.", "erreur");
  }
  return { ok: reponse.ok, statut: reponse.status, donnees };
}


function messageErreur(r) {
  if (r.statut === 0) return "Le serveur est injoignable. Vérifiez que l'application est démarrée.";
  const d = r.donnees;
  if (d && d.errors) return Object.values(d.errors).flat().join(" ");
  if (d && d.detail) return d.detail;
  if (r.statut === 403) return "Votre compte n'a pas le droit d'effectuer cette action.";
  if (r.statut === 404) return "Cette page de l'API est introuvable (404).";
  if (d && d.title) return d.title;
  return "Erreur " + r.statut + ".";
}


function notifier(message, type) {
  const div = document.createElement("div");
  div.className = "toast " + (type === "erreur" ? "toast-erreur" : "toast-ok");
  div.textContent = message;
  $("toasts").appendChild(div);
  setTimeout(() => div.remove(), 4500);
}


function el(balise, classe, texte) {
  const e = document.createElement(balise);
  if (classe) e.className = classe;
  if (texte !== undefined) e.textContent = texte;
  return e;
}

function bouton(texte, classe, action) {
  const b = el("button", classe, texte);
  b.type = "button";
  b.addEventListener("click", action);
  return b;
}

function majuscule(texte) {
  return texte.charAt(0).toUpperCase() + texte.slice(1);
}

function formaterJour(iso) {
  return majuscule(new Date(iso).toLocaleDateString("fr-FR", { weekday: "long", day: "numeric", month: "long" }));
}

function formaterHeure(iso) {
  return new Date(iso).toLocaleTimeString("fr-FR", { hour: "2-digit", minute: "2-digit" });
}

function dureeTexte(debutIso, finIso) {
  const minutes = Math.round((new Date(finIso) - new Date(debutIso)) / 60000);
  const h = Math.floor(minutes / 60);
  const m = minutes % 60;
  if (h === 0) return m + " min";
  if (m === 0) return h + " h";
  return h + " h " + m + " min";
}


function lireDates(idDebut, idFin) {
  const debut = $(idDebut).value;
  const fin = $(idFin).value;
  if (!debut || !fin) return null;
  return { debut: new Date(debut).toISOString(), fin: new Date(fin).toISOString() };
}



function definirMode(inscription) {
  modeInscription = inscription;
  $("tab-connexion").classList.toggle("actif", !inscription);
  $("tab-inscription").classList.toggle("actif", inscription);
  $("btn-auth").textContent = inscription ? "Créer mon compte" : "Se connecter";
  $("aide-mdp").classList.toggle("cache", !inscription);
  $("bloc-cle-admin").classList.toggle("cache", !inscription);
  $("motdepasse").autocomplete = inscription ? "new-password" : "current-password";
  $("msg-auth").textContent = "";
}

async function authentifier() {
  $("msg-auth").textContent = "";
  const email = $("email").value.trim();
  const motDePasse = $("motdepasse").value;

  if (!email || !motDePasse) {
    $("msg-auth").textContent = "Renseignez votre adresse e-mail et votre mot de passe.";
    return;
  }

  const corps = { email: email, password: motDePasse };
  const cle = $("cle-admin").value.trim();
  if (modeInscription && cle) corps.cleAdmin = cle;

  $("btn-auth").disabled = true;
  const r = await api("/api/auth/" + (modeInscription ? "inscription" : "connexion"), {
    method: "POST",
    body: JSON.stringify(corps)
  });
  $("btn-auth").disabled = false;

  if (!r.ok) { $("msg-auth").textContent = messageErreur(r); return; }

  token = r.donnees.token;
  emailConnecte = r.donnees.email;
  roles = r.donnees.roles;
  sessionStorage.setItem("token", token);
  sessionStorage.setItem("email", emailConnecte);
  sessionStorage.setItem("roles", JSON.stringify(roles));
  $("motdepasse").value = "";
  $("cle-admin").value = "";
  await afficherApp();
}

function deconnecter() {
  token = null;
  emailConnecte = null;
  roles = [];
  sessionStorage.clear();
  $("zone-app").classList.add("cache");
  $("barre-utilisateur").classList.add("cache");
  $("zone-connexion").classList.remove("cache");
  $("code-invitation").textContent = "";
}

async function afficherApp() {
  $("zone-connexion").classList.add("cache");
  $("zone-app").classList.remove("cache");
  $("barre-utilisateur").classList.remove("cache");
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
  if (!r.ok) notifier("Impossible de charger les salles : " + messageErreur(r), "erreur");
  salles = r.ok ? r.donnees : [];

  const filtre = $("filtre-salle");
  const choixAdmin = $("admin-salle");
  filtre.replaceChildren();
  choixAdmin.replaceChildren();

  const toutes = el("option", "", "Toutes les salles");
  toutes.value = "";
  filtre.appendChild(toutes);

  if (salles.length === 0) {
    const vide = el("option", "", "Aucune salle : créez-en une d'abord");
    vide.value = "";
    choixAdmin.appendChild(vide);
  }

  for (const s of salles) {
    const texte = s.nom + " (" + s.capacite + " places)";

    const o1 = el("option", "", texte);
    o1.value = s.id;
    filtre.appendChild(o1);

    const o2 = el("option", "", texte);
    o2.value = s.id;
    choixAdmin.appendChild(o2);
  }

  $("stat-salles").textContent = salles.length;
}



async function rafraichirClient() {
  await chargerCreneauxClient();
  await chargerReservationsClient();
}

async function chargerCreneauxClient() {
  const conteneur = $("liste-creneaux");
  conteneur.replaceChildren();

  let url = "/api/creneaux?disponiblesSeulement=true";
  const salle = $("filtre-salle").value;
  if (salle) url += "&ressourceId=" + salle;

  const r = await api(url);
  if (!r.ok) {
    conteneur.appendChild(el("p", "vide vide-erreur", "Impossible de charger les créneaux : " + messageErreur(r)));
    return;
  }
  if (r.donnees.length === 0) {
    conteneur.appendChild(el("p", "vide", "Aucun créneau disponible pour le moment. Revenez bientôt !"));
    return;
  }

  for (const c of r.donnees) {
    const carte = el("article", "creneau");
    carte.appendChild(el("p", "creneau-salle", c.nomRessource));
    carte.appendChild(el("p", "creneau-jour", formaterJour(c.debut)));
    carte.appendChild(el("p", "creneau-heure", formaterHeure(c.debut) + " – " + formaterHeure(c.fin)));
    carte.appendChild(el("p", "creneau-duree", "Durée : " + dureeTexte(c.debut, c.fin)));
    carte.appendChild(bouton("Réserver", "btn btn-principal", () => reserver(c.id)));
    conteneur.appendChild(carte);
  }
}

async function reserver(creneauId) {
  const nom = $("nom").value.trim();
  if (!nom) {
    notifier("Indiquez votre nom avant de réserver.", "erreur");
    $("nom").focus();
    return;
  }

  const r = await api("/api/reservations", {
    method: "POST",
    body: JSON.stringify({ creneauId: creneauId, nomClient: nom })
  });

  if (!r.ok) {
    notifier(messageErreur(r), "erreur");
    await chargerCreneauxClient();   // le créneau a peut-être été pris entre-temps
    return;
  }

  notifier("Réservation confirmée !", "ok");
  await rafraichirClient();
}

async function chargerReservationsClient() {
  const conteneur = $("liste-resa");
  conteneur.replaceChildren();

  const r = await api("/api/reservations/mes-reservations");
  if (!r.ok) {
    conteneur.appendChild(el("p", "vide vide-erreur", "Impossible de charger vos réservations : " + messageErreur(r)));
    return;
  }
  if (r.donnees.length === 0) {
    conteneur.appendChild(el("p", "vide", "Vous n'avez encore aucune réservation."));
    return;
  }

  for (const resa of r.donnees) {
    conteneur.appendChild(creerLigneReservation(resa, false, rafraichirClient));
  }
}



function creerLigneReservation(resa, avecClient, rechargement) {
  const ligne = el("div", "ligne");

  const infos = el("div", "ligne-infos");
  infos.appendChild(el("strong", "", resa.nomRessource));
  infos.appendChild(el("span", "ligne-detail",
    formaterJour(resa.debut) + " · " + formaterHeure(resa.debut) + " – " + formaterHeure(resa.fin)));
  if (avecClient) {
    infos.appendChild(el("span", "ligne-detail", resa.nomClient + " (" + resa.emailClient + ")"));
  }
  ligne.appendChild(infos);

  const actions = el("div", "ligne-actions");
  const annulee = resa.statut === "Annulee";
  actions.appendChild(el("span", "badge " + (annulee ? "badge-erreur" : "badge-ok"), annulee ? "Annulée" : "Confirmée"));
  if (!annulee) {
    actions.appendChild(bouton("Annuler", "btn btn-danger btn-petit", () => annulerReservation(resa.id, rechargement)));
  }
  ligne.appendChild(actions);
  return ligne;
}

async function annulerReservation(id, rechargement) {
  if (!confirm("Voulez-vous vraiment annuler cette réservation ?")) return;

  const r = await api("/api/reservations/" + id + "/annuler", { method: "POST" });
  if (!r.ok) { notifier(messageErreur(r), "erreur"); return; }

  notifier("Réservation annulée.", "ok");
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
  if (!r.ok) { notifier(messageErreur(r), "erreur"); return; }

  notifier("Salle créée.", "ok");
  $("admin-nom").value = "";
  $("admin-description").value = "";
  $("admin-capacite").value = "";
  await chargerSalles();
}

async function publierCreneau() {
  const dates = lireDates("admin-debut", "admin-fin");
  const salleId = Number($("admin-salle").value);
  if (!salleId || !dates) {
    notifier("Choisissez une salle, un début et une fin.", "erreur");
    return;
  }

  const r = await api("/api/creneaux", {
    method: "POST",
    body: JSON.stringify({ ressourceId: salleId, debut: dates.debut, fin: dates.fin })
  });
  if (!r.ok) { notifier(messageErreur(r), "erreur"); return; }

  notifier("Créneau publié.", "ok");
  await chargerCreneauxAdmin();
}

async function chargerCreneauxAdmin() {
  const conteneur = $("admin-liste-creneaux");
  conteneur.replaceChildren();

  const r = await api("/api/creneaux");
  if (!r.ok) {
    conteneur.appendChild(el("p", "vide vide-erreur", "Impossible de charger les créneaux : " + messageErreur(r)));
    return;
  }

  $("stat-creneaux").textContent = r.donnees.length;
  if (r.donnees.length === 0) {
    conteneur.appendChild(el("p", "vide", "Aucun créneau publié. Utilisez le formulaire ci-dessus."));
    return;
  }

  for (const c of r.donnees) {
    const ligne = el("div", "ligne");

    const infos = el("div", "ligne-infos");
    infos.appendChild(el("strong", "", c.nomRessource));
    infos.appendChild(el("span", "ligne-detail",
      formaterJour(c.debut) + " · " + formaterHeure(c.debut) + " – " + formaterHeure(c.fin)));
    ligne.appendChild(infos);

    const actions = el("div", "ligne-actions");
    actions.appendChild(el("span", "badge " + (c.disponible ? "badge-ok" : "badge-info"), c.disponible ? "Disponible" : "Réservé"));
    if (c.disponible) {
      actions.appendChild(bouton("Supprimer", "btn btn-danger btn-petit", () => supprimerCreneau(c.id)));
    }
    ligne.appendChild(actions);
    conteneur.appendChild(ligne);
  }
}

async function supprimerCreneau(id) {
  if (!confirm("Supprimer ce créneau ?")) return;

  const r = await api("/api/creneaux/" + id, { method: "DELETE" });
  if (!r.ok) { notifier(messageErreur(r), "erreur"); return; }

  notifier("Créneau supprimé.", "ok");
  await chargerCreneauxAdmin();
}

async function chargerReservationsAdmin() {
  const conteneur = $("admin-liste-resa");
  conteneur.replaceChildren();

  const r = await api("/api/reservations");
  if (!r.ok) {
    conteneur.appendChild(el("p", "vide vide-erreur", "Impossible de charger les réservations : " + messageErreur(r)));
    return;
  }

  $("stat-resa").textContent = r.donnees.filter((x) => x.statut !== "Annulee").length;
  if (r.donnees.length === 0) {
    conteneur.appendChild(el("p", "vide", "Aucune réservation pour le moment."));
    return;
  }

  for (const resa of r.donnees) {
    conteneur.appendChild(creerLigneReservation(resa, true, rafraichirAdmin));
  }
}

async function genererInvitation() {
  const r = await api("/api/invitations", { method: "POST" });
  if (!r.ok) { notifier(messageErreur(r), "erreur"); return; }

  $("code-invitation").textContent = r.donnees.code;
  notifier("Clé générée. Copiez-la maintenant : elle ne sera plus affichée.", "ok");
}



$("form-auth").addEventListener("submit", (e) => { e.preventDefault(); authentifier(); });
$("tab-connexion").addEventListener("click", () => definirMode(false));
$("tab-inscription").addEventListener("click", () => definirMode(true));
$("btn-deconnexion").addEventListener("click", deconnecter);
$("filtre-salle").addEventListener("change", chargerCreneauxClient);
$("btn-creer-salle").addEventListener("click", creerSalle);
$("btn-publier").addEventListener("click", publierCreneau);
$("btn-invitation").addEventListener("click", genererInvitation);

definirMode(false);
if (token) afficherApp();