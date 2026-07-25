# Zone Morte

**Masquer une bande d'écran cassée (pixels morts) sous Windows** — et continuer à utiliser l'appareil normalement.

Ton écran a une bande de pixels morts ou cassés (chute, dalle abîmée) ? **Zone Morte** recouvre la zone défectueuse d'une bande noire et empêche les fenêtres de s'y afficher. Tu retrouves un écran propre et utilisable, **sans changer la dalle**.

## ✨ Fonctionnalités

- ✔ Fonctionne sur tout PC / tablette **Windows**
- ✔ Détection automatique de la résolution
- ✔ 4 côtés au choix (gauche, droite, haut, bas), taille réglable au curseur
- ✔ Les fenêtres agrandies se **collent** au bord de la bande
- ✔ Recouvre aussi la **barre des tâches** dans la zone morte
- ✔ Se relance tout seul au démarrage
- ✔ Un seul fichier, **aucune installation**, réversible en un clic

## ⬇️ Téléchargement

Va dans **[Releases](../../releases)** et télécharge `ZoneMorte.exe`, puis double-clique dessus.

## 🖱️ Utilisation

1. Double-clic sur `ZoneMorte.exe`.
2. Choisis le **côté cassé** (Gauche / Droite / Haut / Bas).
3. Glisse le **curseur** jusqu'à couvrir pile la zone cassée.
4. Coche « Revenir tout seul à chaque démarrage », puis **Enregistrer**.

Pour tout remettre comme avant : relance l'outil → **« Tout désactiver / remettre normal »**.

## 🛡️ Antivirus (faux positif)

`ZoneMorte.exe` est un programme récent et **non signé numériquement**. Certains antivirus peuvent le signaler à tort (faux positif) — c'est fréquent pour les petits utilitaires indépendants. Le **code source complet est ici**, entièrement vérifiable. Il suffit d'autoriser le fichier dans ton antivirus.

## 🔧 Compiler soi-même

Le compilateur C# est fourni avec Windows. Dans le dossier du projet :

```bat
"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /out:ZoneMorte.exe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll ZoneMorte.cs
```

## 📄 Licence

**Tous droits réservés © 2026 Damien Abgrall (DamLab).** Voir [LICENSE](LICENSE).
Le code est consultable, mais sa revente ou redistribution est interdite sans autorisation.
