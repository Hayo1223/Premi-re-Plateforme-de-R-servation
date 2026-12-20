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

      if (reponse.status === 401 && token) deconnecter(); // badge expiré
      return { ok: reponse.ok, statut: reponse.status, donnees };
    }

    function messageErreur(r) {
      const d = r.donnees;
      if (d && d.errors) return Object.values(d.errors).flat().join(" ");
      if (d && d.detail) return d.detail;
      if (d && d.title) return d.title;
      return "Erreur " + r.statut;
    }

    function afficherResa(message, succes) {
      const p = $("msg-resa");
      p.textContent = message;
      p.className = succes ? "ok" : "erreur";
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
      sessionStorage.setItem("roles", JSON.stringify(roles));
      sessionStorage.setItem("token", token);
      sessionStorage.setItem("email", emailConnecte);
      await afficherApp();
    }

    function deconnecter() {
      token = null;
      emailConnecte = null;
      roles = [];
      $("zone-admin").classList.add("cache");
      sessionStorage.clear();
      $("zone-app").classList.add("cache");
      $("zone-connexion").classList.remove("cache");
    }

    async function afficherApp() {
      $("zone-connexion").classList.add("cache");
      $("zone-app").classList.remove("cache");
      $("utilisateur").textContent = emailConnecte;
      if (roles.includes("Admin")) {
          $("zone-admin").classList.remove("cache");
        } else {
            $("zone-admin").classList.add("cache");
          }
      await chargerRessources();
      await chargerReservations();
    }

    async function chargerRessources() {
      const r = await api("/api/ressources");
      const liste = $("ressource");
      liste.replaceChildren();
      if (!r.ok) return;
      for (const res of r.donnees) {
        const option = document.createElement("option");
        option.value = res.id;
        option.textContent = res.nom + " (" + res.capacite + " places)";
        liste.appendChild(option);
      }
    }

    function lireCreneau() {
      const debut = $("debut").value;
      const fin = $("fin").value;
      if (!debut || !fin) return null;
      return { debut: new Date(debut).toISOString(), fin: new Date(fin).toISOString() };
    }

    async function verifier() {
      const c = lireCreneau();
      if (!c) { afficherResa("Choisissez un début et une fin.", false); return; }
      const url = "/api/ressources/" + $("ressource").value + "/disponibilite"
        + "?debut=" + encodeURIComponent(c.debut) + "&fin=" + encodeURIComponent(c.fin);
      const r = await api(url);
      if (!r.ok) { afficherResa(messageErreur(r), false); return; }
      afficherResa(r.donnees ? "Créneau disponible." : "Créneau déjà pris.", r.donnees);
    }

    async function reserver() {
      const c = lireCreneau();
      const nom = $("nom").value.trim();
      if (!c || !nom) { afficherResa("Renseignez votre nom et le créneau.", false); return; }

      const r = await api("/api/reservations", {
        method: "POST",
        body: JSON.stringify({
          ressourceId: Number($("ressource").value),
          nomClient: nom,
          emailClient: emailConnecte,
          debut: c.debut,
          fin: c.fin
        })
      });
      if (!r.ok) { afficherResa(messageErreur(r), false); return; }
      afficherResa("Réservation confirmée !", true);
      await chargerReservations();
    }

    async function chargerReservations() {
      const r = await api("/api/reservations/mes-reservations");
      const ul = $("liste-resa");
      ul.replaceChildren();
      if (!r.ok) return;

      for (const resa of r.donnees) {
        const li = document.createElement("li");
        li.textContent = "Ressource " + resa.ressourceId + " : "
          + new Date(resa.debut).toLocaleString("fr-FR") + " → "
          + new Date(resa.fin).toLocaleString("fr-FR")
          + " (" + resa.statut + ") ";

        if (resa.statut !== "Annulee") {
          const bouton = document.createElement("button");
          bouton.textContent = "Annuler";
          bouton.addEventListener("click", () => annuler(resa.id));
          li.appendChild(bouton);
        }
        ul.appendChild(li);
      }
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

  const p = $("msg-admin");
  if (!r.ok) {
    p.textContent = messageErreur(r);
    p.className = "erreur";
    return;
  }

  p.textContent = "Salle créée.";
  p.className = "ok";
  $("admin-nom").value = "";
  $("admin-description").value = "";
  $("admin-capacite").value = "";
  await chargerRessources(); 
}

    async function annuler(id) {
      const r = await api("/api/reservations/" + id + "/annuler", { method: "POST" });
      if (!r.ok) { afficherResa(messageErreur(r), false); return; }
      await chargerReservations();
    }

    $("btn-connexion").addEventListener("click", () => authentifier("connexion"));
    $("btn-inscription").addEventListener("click", () => authentifier("inscription"));
    $("btn-deconnexion").addEventListener("click", deconnecter);
    $("btn-verifier").addEventListener("click", verifier);
    $("btn-reserver").addEventListener("click", reserver);
    $("btn-creer-salle").addEventListener("click", creerSalle);

    if (token) afficherApp();