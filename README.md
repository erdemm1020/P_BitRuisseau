# BitRuisseau

Médiathèque audio partagée avec un protocole P2P. Projet réalisé à l'ETML, 2ème trimestre, 24 périodes.

## Informations

| | |
|---|---|
| Élève | Erdem Köse (CID3b) |
| Client | Xavier Carrel |
| Dates | 11.11.2026 au 23.12.2026 |

## Le projet

BitRuisseau est un lecteur de médiathèque. On choisit un dossier avec ses fichiers audio, on les consulte et on les joue. Une fois connecté au réseau, on peut aussi voir les médiathèques des autres, regarder ce qu'elles contiennent et importer un son chez soi pour l'écouter même quand l'autre médiathèque est éteinte.

## Objectifs

Produit
- Pouvoir consulter et jouer ses fichiers audio depuis une seule application
- Pouvoir partager sa médiathèque avec d'autres utilisateurs, sans serveur central (P2P)
- Pouvoir importer un son d'une médiathèque distante pour l'écouter hors connexion

Pédagogiques
- **Travailler en groupe** : collaborer et se mettre d'accord avec les autres
- **Faire une analyse fonctionnelle en user stories** : décrire les besoins du point de vue de l'utilisateur
- **Tenir un journal de travail** : noter régulièrement l'avancement et les problèmes rencontrés
- **Livrer le projet** : rendre dans les délais une application qui fonctionne
- **Bien doser l'utilisation de l'IA** : s'en servir comme aide tout en comprenant son travail

## User stories

| # | User story | Critères d'acceptation |
|---|---|---|
| US1 | En tant qu'utilisateur, je veux définir le dossier qui contient ma musique, afin que l'application affiche mes fichiers. | • Au premier démarrage, une fenêtre me demande de choisir le dossier. Je parcours mes dossiers et je valide • Si je ferme la fenêtre sans choisir, l'application utilise le dossier Musique situé à côté d'elle • Le chemin du dossier utilisé est affiché sous la liste • Aux démarrages suivants, l'application reprend le même dossier sans me le redemander • Avec Ctrl+O, je peux choisir un autre dossier, et la liste se met à jour • Si le dossier n'existe plus, un message me l'indique et la fenêtre de choix s'ouvre |
| US2 | En tant qu'utilisateur, je veux voir la liste de mes contenus locaux, afin de savoir ce que je possède. | • Chaque contenu affiche : Titre, Artiste, Année, Durée, Taille du fichier • La durée et la taille sont lisibles (mm:ss, Ko/Mo) • Un dossier vide affiche un message « Aucun contenu » |
| US3 | En tant qu'utilisateur, je veux voir les médiathèques disponibles et consulter le contenu de l'une d'elles, afin de découvrir ce que les autres partagent. | • Une fois connecté (Ctrl+K), la liste des médiathèques disponibles sur le réseau s'affiche • Je peux actualiser la liste (bouton Actualiser ou Ctrl+R) • Je peux ouvrir une médiathèque et voir ses contenus • Si aucune médiathèque n'est trouvée, ou si l'une devient injoignable, un message s'affiche |
| US4 | En tant qu'utilisateur, je veux importer un son d'une médiathèque distante dans ma médiathèque locale, afin de pouvoir l'écouter même quand la médiathèque distante est arrêtée. | • Je peux lancer l'import depuis la liste d'une médiathèque distante • Le fichier est copié dans mon dossier local et apparaît dans ma liste • Il reste lisible quand la médiathèque distante est éteinte • Un échec d'import (connexion coupée, fichier déjà présent) affiche un message |
| US5 | En tant qu'utilisateur, je veux lire un contenu de ma médiathèque, afin de l'écouter. | • Je peux lancer la lecture d'un contenu depuis la liste • Je peux mettre en pause, reprendre et arrêter • Le titre en cours de lecture est affiché • Un fichier illisible affiche un message sans faire planter l'application |
| US6 | En tant qu'utilisateur, je veux que ma médiathèque apparaisse sur le réseau, afin de laisser les autres consulter et importer mes contenus. | • Quand je me connecte (Ctrl+K), ma médiathèque est annoncée sur le réseau • Un autre utilisateur la voit dans sa liste des médiathèques disponibles • Il peut consulter mes contenus (Titre, Artiste, Durée, Taille) • Quand je ferme l'application, ma médiathèque disparaît de sa liste |
| US7 | En tant qu'utilisateur, je veux trier ou rechercher dans ma liste de contenus, afin de trouver un titre sans tout parcourir. | • Je peux trier par Titre, Artiste, Année, Durée ou Taille • Je peux filtrer la liste en tapant du texte (titre ou artiste) • Si rien ne correspond, un message « Aucun résultat » s'affiche • Effacer la recherche ramène la liste complète |

L'US7 n'est pas dans le cahier des charges, elle ne sera faite que s'il reste du temps.

## Planification

| Semaine | Travail prévu |
|---|---|
| 1 | Analyse UX/UI du standalone, maquettes et rédaction des US |
| 2 | Mediaplayer standalone : US1 (dossier des contenus) et US2 (liste des contenus) |
| 3 | Analyse UX/UI du connecté et US6 (ma médiathèque visible sur le réseau) |
| 4 | US3 (liste des médiathèques, contenu d'une médiathèque distante) |
| 5 | US4 (import d'un son) et US5 (lecture des contenus) |
| 6 | Tests, corrections, finitions et rendu. US7 s'il reste du temps |

Cette planification est une estimation, je la corrigerai dans le journal de travail si le rythme change.

## Architecture

```
+-------------------------------------------+
|                 Interface                 |
| page principale, listes, lecteur          |
+-------------------------------------------+
      |               |               |
      v               v               v
+-------------+ +-------------+ +-------------+
| Médiathèque | |   Lecteur   | |  Réseau P2P |
|   locale    | |             | |             |
+-------------+ +-------------+ +-------------+
      |                               |
      v                               v
+-------------+               +---------------+
|  Dossier    |               | Médiathèques  |
| des fichiers|               | des autres    |
+-------------+               +---------------+
```

L'interface ne fait que de l'affichage : elle appelle les trois autres parties.

- Médiathèque locale : lit le dossier choisi, retrouve le titre, l'artiste, l'année, la durée et la taille de chaque fichier (US1, US2).
- Lecteur : joue un fichier de la médiathèque, avec pause, reprise et arrêt (US5).
- Réseau P2P : annonce ma médiathèque, trouve celles des autres, lit leur contenu et importe un fichier dans mon dossier local (US3, US4, US6).
  - Il utilise libp2p avec QUIC (qui passe par UDP). Si QUIC n'est pas disponible sur l'ordinateur, l'application utilise TCP à la place, et l'onglet Explorer affiche le transport utilisé.
  - Les autres sont trouvés avec mDNS, donc seulement sur le même réseau local.
  - Les messages échangés sont décrits dans `src/lib/music.proto` (protobuf). Le protocole s'appelle `/bitruisseau/1.0.0`.
  - Un son est envoyé par morceaux de 256 Ko, et à la fin je vérifie le fichier avec son empreinte BLAKE3.
  - Mon peer ID (mon identité sur le réseau) est gardé dans le fichier `.peerkey`, à côté de l'application, pour qu'il ne change pas à chaque lancement.

Un fichier importé est copié dans le dossier local, il passe ensuite par la médiathèque locale comme les autres. C'est ce qui permet de l'écouter quand l'autre médiathèque est éteinte.

Ce schéma est le plan de départ, je le corrigerai si la structure du code change.

## Prérequis

- **.NET 10 SDK ou plus récent** (le SDK, pas seulement le runtime, pour pouvoir utiliser `dotnet run`).
  Vérifier la version installée : `dotnet --version`
- **Git**, pour cloner le dépôt.
- **Accès Internet au premier lancement** : `dotnet run` télécharge les dépendances depuis NuGet.
  Sans réseau, la première compilation échoue. Les paquets utilisés sont :
  Terminal.Gui 2.6.0 (l'interface), TagLibSharp 2.3.0 (les métadonnées des mp3), SoundFlow 1.4.2 (la lecture audio),
  Nethermind.Libp2p 1.2.3 (le réseau P2P), Blake3 3.1.0 (l'empreinte des fichiers) et Grpc.Tools 2.86.0 (génère le code protobuf).
- **Des fichiers `.mp3`** dans le dossier `Musique` : pas obligatoires pour lancer l'application,
  mais sans eux le tableau reste vide et le message « aucun contenu » s'affiche.
- **QUIC** (pour le réseau) :
  - Windows : rien à faire, il est fourni avec .NET.
  - macOS : `brew install libmsquic`, puis lancer l'application avec
    `DYLD_FALLBACK_LIBRARY_PATH=$DYLD_FALLBACK_LIBRARY_PATH:$(brew --prefix)/lib dotnet run`
  - Linux : installer le paquet `libmsquic`.
  - Sans libmsquic, l'application marche quand même, mais en TCP.
- **Pour tester la partie réseau** : deux ordinateurs sur le même réseau local (ou deux copies de l'application sur le même ordinateur).
  Le Wi-Fi de l'école peut bloquer mDNS, et le pare-feu peut demander d'autoriser les connexions entrantes.

## Installation

Pour commencer il faut cloner le repo : 
```sh
git clone https://github.com/erdemm1020/P_BitRuisseau.git

cd P_BitRuisseau/src

dotnet run
```

## Utilisation

| Touche | Action |
|---|---|
| Tab | Changer de zone (menu de gauche / contenu) |
| Flèches haut et bas | Naviguer dans le menu ou dans les tableaux |
| Entrée | Lire un son de ma médiathèque, ouvrir une médiathèque dans l'Explorer, importer un son |
| Ctrl+P | Pause / reprise |
| Ctrl+X | Arrêter la lecture |
| Ctrl+O | Choisir un autre dossier de musique |
| Ctrl+K | Se connecter au réseau / se déconnecter |
| Ctrl+R | Actualiser la liste des médiathèques (ou le bouton Actualiser) |
| Échap | Revenir à la liste des médiathèques quand j'en regarde une |
| Ctrl+Q | Quitter |

La connexion au réseau n'est pas automatique : il faut faire Ctrl+K dans l'onglet Explorer. Tant que je ne suis pas connecté, personne ne me voit.

Pour tester le réseau tout seul, je copie le dossier `src/bin/Debug/net10.0` en deux, je mets un autre dossier de musique dans chaque copie, et je lance les deux. Chaque copie a son propre `.peerkey`, donc son propre peer ID.

## Tests

Pour l'instant je n'ai pas de tests automatiques dans le projet. Les tests ci-dessous ont été faits en lançant l'application (ou deux copies de l'application sur mon Mac) et en regardant le résultat. Une partie a été faite avec un script qui appuie sur les touches à ma place, avec l'aide de Claude.

| US | Cas testé | Résultat |
|---|---|---|
| US1 | Premier démarrage : la fenêtre de choix du dossier s'ouvre | OK |
| US1 | Je ferme la fenêtre sans choisir : le dossier Musique est utilisé | OK |
| US1 | Redémarrage : le même dossier est repris sans rien demander | OK |
| US1 | Ctrl+O change de dossier et la liste se met à jour | OK |
| US1 | Dossier supprimé : un message s'affiche et la fenêtre de choix s'ouvre | OK |
| US2 | La liste affiche Titre, Artiste, Année, Durée et Taille (mm:ss, Ko/Mo) | OK |
| US2 | Fichier sans métadonnées : « Inconnu » est affiché | OK |
| US2 | Dossier vide : le message « Aucun contenu » s'affiche | OK |
| US5 | Entrée lance la lecture, le titre est affiché | OK |
| US5 | Pause, reprise et arrêt (Ctrl+P, Ctrl+X), le titre reste affiché en pause | OK |
| US6 | Ctrl+K : mon peer ID s'affiche et l'autre application me voit avec mon nom | OK |
| US6 | Je ferme l'application : je disparais de la liste de l'autre en moins de 2 secondes | OK |
| US6 | Mon peer ID est le même après un redémarrage | OK |
| US6 | Avec libmsquic l'application utilise QUIC, sans libmsquic elle utilise TCP, et les deux marchent | OK |
| US3 | La liste affiche le nom, le nombre de titres, l'IP et le peer ID des autres | OK |
| US3 | Entrée sur une médiathèque affiche ses sons (Titre, Artiste, Durée, Taille) | OK |
| US3 | Le bouton Actualiser et Ctrl+R actualisent la liste | OK |
| US3 | Aucune médiathèque trouvée : un message s'affiche | OK |
| US4 | Entrée sur un son : le fichier est copié dans mon dossier, identique à l'original | OK |
| US4 | Import d'un son déjà présent : un message d'erreur s'affiche | OK |
| US4 | Import d'un son en QUIC et en TCP : le fichier est identique à l'original | OK |

À tester encore (pas fait) :
- avec deux vrais ordinateurs, et sur le Wi-Fi de l'école
- une connexion coupée pendant un import
- un fichier reçu corrompu (le code vérifie l'empreinte, mais je n'ai pas fabriqué de fichier abîmé)
- un fichier mp3 illisible (US5)
- un ordinateur en QUIC et un autre en TCP : dans mon test ils se voyaient, mais je n'ai pas testé l'import
- l'échange avec l'application d'un camarade (le protocole n'est pas le même)

## Bilan par US

Le bilan sera rempli au fur et au mesure

| US | Résultat | Déroulement | Dette technique | Problèmes restants | Apprentissage |
|---|---|---|---|---|---|
| US1 | | | | | |
| US2 | | | | | |
| US3 | | | | | |
| US4 | | | | | |
| US5 | | | | | |
| US6 | | | | | |
| US7 | | | | | |

## Documentation

- Journal de travail : [`docs/JdT-Kose-P_BitRuisseau.pdf`](docs/JdT-Kose-P_BitRuisseau.pdf)

- Planification : voir la section [Planification](#planification)

- Maquettes : dans le dossier `docs/maquettes/`

- Messages du réseau : [`src/lib/music.proto`](src/lib/music.proto)

## Utilisation de l'IA

J'ai utilisé l'IA (Claude) pour :
- créer les maquettes
- préparer le modèle du journal de travail (le contenu est écrit par moi) et le mettre en PDF
- faire le dessin d'architecture dans le rapport
- relire mon README par rapport au cahier des charges, et réécrire une partie du texte des user stories et du README

Claude m'a aussi donné ou écrit du code. Je le dis ici pour que ce soit clair :
- le lecteur audio avec SoundFlow (`AudioPlayer.cs`) et la lecture, la pause et l'arrêt dans la page principale (US5), et la correction de deux bugs de l'US5
- la lecture des métadonnées avec TagLibSharp (`LocalLibrary.cs`)
- le choix du dossier de musique avec la fenêtre et le fichier `.initpbitruisseau` (US1)
- tout le réseau (`Network.cs`) : libp2p, mDNS, les messages protobuf, l'import d'un son par morceaux, le peer ID gardé dans `.peerkey`, le nom et l'IP des pairs (US3, US4, US6)
- les tableaux de l'onglet Explorer (`PeerTable.cs`, `RemoteSongTable.cs`) et le bouton Actualiser
- les scripts qui ont servi à tester l'application avec deux instances (ils ne sont pas dans le dépôt)
- l'enlèvement des commentaires du code et la réécriture de l'historique git, que j'ai demandés

Le fichier `music.proto` vient du schéma du document `docs/Libp2p.pdf` de mon camarade. Les commits sont faits à mon nom.

Ce que j'ai fait moi-même, relu ou modifié dans ce code : *(à compléter par moi)*

### 02.12.2026
Ce jour-là, j'ai utilisé l'IA pour comprendre les librairies de mon projet, mais aussi pour relire mon code et avoir un code bien structuré, avec des commentaires simples.
