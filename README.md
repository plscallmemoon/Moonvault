# Moonvault

<img src="android/res/drawable/icon.png" width="96" alt="Moonvault">

* **[English](#en)**
  * [Features](#en-1)
  * [Installation](#en-2)
  * [Sync](#en-3)
  * [Usage](#en-4)
  * [Security](#en-5)
  * [Build it yourself](#en-6)
  * [Note](#en-7)
* **[Deutsch](#de)**
  * [Features](#de-1)
  * [Installation](#de-2)
  * [Sync](#de-3)
  * [Bedienung](#de-4)
  * [Sicherheit](#de-5)
  * [Selber bauen](#de-6)
  * [Hinweis](#de-7)
* **[Español](#es)**
  * [Funciones](#es-1)
  * [Instalación](#es-2)
  * [Sincronización](#es-3)
  * [Uso](#es-4)
  * [Seguridad](#es-5)
  * [Compilar](#es-6)
  * [Nota](#es-7)
* **[Français](#fr)**
  * [Fonctionnalités](#fr-1)
  * [Installation](#fr-2)
  * [Synchronisation](#fr-3)
  * [Utilisation](#fr-4)
  * [Sécurité](#fr-5)
  * [Compiler](#fr-6)
  * [Remarque](#fr-7)
* **[中文](#zh)**
  * [功能](#zh-1)
  * [安装](#zh-2)
  * [同步](#zh-3)
  * [使用方法](#zh-4)
  * [安全性](#zh-5)
  * [自行构建](#zh-6)
  * [说明](#zh-7)
* **[日本語](#ja)**
  * [機能](#ja-1)
  * [インストール](#ja-2)
  * [同期](#ja-3)
  * [使い方](#ja-4)
  * [セキュリティ](#ja-5)
  * [自分でビルド](#ja-6)
  * [注意](#ja-7)

---

<a id="en"></a>

## English

Moonvault is a private notes app for Windows and Android. Your notes are encrypted with your password and sync directly between PC and phone in your own Wi‑Fi. No account, no cloud, no server on the internet.

<a id="en-1"></a>

### Features

* Encrypted notes with images on PC and phone
* Sync at the press of a button, the local server only runs until the transfer is done
* Version history for every file, old versions can be restored
* People list: type `@` and see every place where a person is mentioned
* Copy fields: type `/` and copy the content with one click
* Import and export as TXT or as encrypted `.snp` package
* Recovery code plus security question if you forget your password
* Light and dark mode

<a id="en-2"></a>

### Installation

* **PC:** start [`Moonvault.exe`](download/Moonvault.exe) (Windows 10 or 11). It is not signed, so Windows shows a warning. Click "More info" and then "Run anyway".
* **Phone:** copy [`Moonvault.apk`](download/Moonvault.apk) to your phone, open it and allow the installation (Android 6 or newer).
* Set the **same password** on both devices and write down the recovery code. Each device has its own code.
* The app itself is currently only available in German.

<a id="en-3"></a>

### Sync

1. Connect PC and phone to the same Wi‑Fi.
2. Click **Sync** on the PC. The address is shown.
3. Tap **Sync** on the phone and enter the address.
4. The server stops after the transfer, after 3 minutes without activity or after 3 wrong passwords.

If a file was changed on both sides, the newer one wins and the other one stays in the history. Allow access for **private networks** if the Windows firewall asks.

<a id="en-4"></a>

### Usage

| Action | How |
| --- | --- |
| Mention a person | `@` |
| Insert a copy field | `/` at the start of a line or after a space |
| Insert an image | It is shown below or next to the text |
| Lock | Button **Sperren** on the PC, the phone locks after 2 minutes in the background |

<a id="en-5"></a>

### Security

* AES 256 (CBC) with HMAC SHA 256, key from your password via PBKDF2 with 200,000 rounds
* Notes, history, images, people and sync data are encrypted. **TXT exports and the clipboard are plain text.**
* Sync uses HTTP with encrypted content. Someone recording your Wi‑Fi could try passwords offline, so use a long passphrase and only sync in your own network.
* Whoever has the recovery code, the security answer and the vault files can read your notes
* **Not independently audited.** Please use a proven password manager for passwords and bank data.

<a id="en-6"></a>

### Build it yourself

* **PC on Windows:** run `pc\build.bat`.
* **APK on Linux or WSL:** set your own password in `KEYSTORE_PASS` and run `android/build.sh`. A signing key is created on the first build. Keep it safe and never upload it.
* **Tests:** `bash test/all.sh` (Linux with Mono, Java and Python with `cryptography`).

<a id="en-7"></a>

### Note

**Open source hobby project.** You may use, change and share the code for free. If you publish a changed version, it has to stay open source too (GPLv3 or later).

No warranty. Make a backup before you trust it with important things. Uninstalling the Android app deletes all notes on the phone.

[↑ Top](#moonvault)

---

<a id="de"></a>

## Deutsch

Moonvault ist eine private Notiz App für Windows und Android. Deine Notizen werden mit deinem Passwort verschlüsselt und direkt zwischen PC und Handy im eigenen WLAN abgeglichen. Ohne Account, ohne Cloud und ohne Server im Internet.

<a id="de-1"></a>

### Features

* Verschlüsselte Notizen mit Bildern auf PC und Handy
* Sync auf Knopfdruck, der lokale Server läuft nur bis die Übertragung fertig ist
* Verlauf für jede Datei, alte Versionen lassen sich wiederherstellen
* Personenliste: `@` tippen und alle Stellen sehen, an denen jemand erwähnt wird
* Kopierfelder: `/` tippen und den Inhalt mit einem Klick kopieren
* Import und Export als TXT oder als verschlüsseltes `.snp` Paket
* Wiederherstellungscode plus Sicherheitsfrage, falls du dein Passwort vergisst
* Heller und dunkler Modus

<a id="de-2"></a>

### Installation

* **PC:** [`Moonvault.exe`](download/Moonvault.exe) starten (Windows 10 oder 11). Sie ist nicht signiert, deshalb warnt Windows. Klick auf „Weitere Informationen“ und dann auf „Trotzdem ausführen“.
* **Handy:** [`Moonvault.apk`](download/Moonvault.apk) aufs Handy kopieren, öffnen und die Installation erlauben (Android 6 oder neuer).
* Auf beiden Geräten **dasselbe Passwort** festlegen und den Wiederherstellungscode aufschreiben. Jedes Gerät hat einen eigenen.
* Die App selbst gibt es zurzeit nur auf Deutsch.

<a id="de-3"></a>

### Sync

1. PC und Handy ins selbe WLAN bringen.
2. Am PC auf **Sync** klicken. Die Adresse wird angezeigt.
3. Am Handy auf **Sync** tippen und die Adresse eingeben.
4. Der Server stoppt nach der Übertragung, nach 3 Minuten ohne Aktivität oder nach 3 falschen Passwörtern.

Wurde eine Datei auf beiden Seiten geändert, gewinnt die neuere und die andere bleibt im Verlauf. Falls die Windows Firewall fragt, den Zugriff für **private Netzwerke** erlauben.

<a id="de-4"></a>

### Bedienung

| Aktion | So geht's |
| --- | --- |
| Person erwähnen | `@` |
| Kopierfeld einfügen | `/` am Zeilenanfang oder nach einem Leerzeichen |
| Bild einfügen | Es wird unter oder neben dem Text angezeigt |
| Sperren | Button **Sperren** am PC, das Handy sperrt nach 2 Minuten im Hintergrund |

<a id="de-5"></a>

### Sicherheit

* AES 256 (CBC) mit HMAC SHA 256, Schlüssel aus deinem Passwort per PBKDF2 mit 200.000 Runden
* Notizen, Verlauf, Bilder, Personen und Sync Daten sind verschlüsselt. **TXT Exporte und die Zwischenablage sind Klartext.**
* Der Sync läuft über HTTP mit verschlüsseltem Inhalt. Wer dein WLAN mitschneidet, könnte Passwörter offline durchprobieren. Nimm also eine lange Passphrase und synchronisiere nur im eigenen Netz.
* Wer Wiederherstellungscode, Sicherheitsantwort und Tresordateien hat, kann deine Notizen lesen
* **Nicht unabhängig geprüft.** Für Passwörter und Bankdaten nimm bitte einen bewährten Passwortmanager.

<a id="de-6"></a>

### Selber bauen

* **PC unter Windows:** `pc\build.bat` ausführen.
* **APK unter Linux oder WSL:** eigenes Passwort in `KEYSTORE_PASS` setzen und `android/build.sh` starten. Beim ersten Bauen entsteht ein Signierschlüssel. Gut aufheben und niemals hochladen.
* **Tests:** `bash test/all.sh` (Linux mit Mono, Java und Python mit `cryptography`).

<a id="de-7"></a>

### Hinweis

**Open Source Hobbyprojekt.** Du darfst den Code kostenlos nutzen, ändern und weitergeben. Wenn du eine geänderte Version veröffentlichst, muss sie auch Open Source bleiben (GPLv3 oder neuer).

Ohne Garantie. Mach ein Backup, bevor du wichtige Sachen darin speicherst. Beim Deinstallieren der Android App werden alle Notizen auf dem Handy gelöscht.

[↑ Nach oben](#moonvault)

---

<a id="es"></a>

## Español

Moonvault es una app de notas privada para Windows y Android. Tus notas se cifran con tu contraseña y se sincronizan directamente entre el PC y el móvil en tu propia red wifi. Sin cuenta, sin nube y sin servidor en internet.

<a id="es-1"></a>

### Funciones

* Notas cifradas con imágenes en PC y móvil
* Sincronización con un botón, el servidor local solo funciona hasta terminar
* Historial de cada archivo, las versiones antiguas se pueden restaurar
* Lista de personas: escribe `@` y verás todos los sitios donde se menciona a alguien
* Campos para copiar: escribe `/` y copia el contenido con un clic
* Importar y exportar como TXT o como paquete cifrado `.snp`
* Código de recuperación y pregunta de seguridad por si olvidas la contraseña
* Modo claro y oscuro

<a id="es-2"></a>

### Instalación

* **PC:** abre [`Moonvault.exe`](download/Moonvault.exe) (Windows 10 u 11). No está firmado, por eso Windows avisa. Haz clic en "Más información" y luego en "Ejecutar de todas formas".
* **Móvil:** copia [`Moonvault.apk`](download/Moonvault.apk) al móvil, ábrelo y permite la instalación (Android 6 o superior).
* Usa la **misma contraseña** en ambos dispositivos y apunta el código de recuperación. Cada dispositivo tiene el suyo.
* La app solo está disponible en alemán por ahora.

<a id="es-3"></a>

### Sincronización

1. Conecta el PC y el móvil a la misma wifi.
2. Haz clic en **Sync** en el PC. Se muestra la dirección.
3. Toca **Sync** en el móvil e introduce la dirección.
4. El servidor se detiene al terminar, tras 3 minutos sin actividad o tras 3 contraseñas incorrectas.

Si un archivo cambió en ambos lados, gana el más reciente y el otro queda en el historial. Permite el acceso a **redes privadas** si el firewall de Windows pregunta.

<a id="es-4"></a>

### Uso

| Acción | Cómo |
| --- | --- |
| Mencionar a una persona | `@` |
| Insertar campo para copiar | `/` al inicio de línea o tras un espacio |
| Insertar imagen | Se muestra debajo o al lado del texto |
| Bloquear | Botón **Sperren** en el PC, el móvil se bloquea tras 2 minutos en segundo plano |

<a id="es-5"></a>

### Seguridad

* AES 256 (CBC) con HMAC SHA 256, clave derivada de tu contraseña con PBKDF2 y 200.000 rondas
* Notas, historial, imágenes, personas y datos de sincronización están cifrados. **Las exportaciones TXT y el portapapeles son texto plano.**
* La sincronización usa HTTP con contenido cifrado. Quien grabe tu wifi podría probar contraseñas sin conexión. Usa una frase larga y sincroniza solo en tu red.
* Quien tenga el código, la respuesta de seguridad y los archivos puede leer tus notas
* **Sin auditoría independiente.** Para contraseñas y datos bancarios usa un gestor de contraseñas reconocido.

<a id="es-6"></a>

### Compilar

* **PC en Windows:** ejecuta `pc\build.bat`.
* **APK en Linux o WSL:** pon tu propia contraseña en `KEYSTORE_PASS` y ejecuta `android/build.sh`. La primera vez se crea una clave de firma. Guárdala bien y nunca la subas.
* **Pruebas:** `bash test/all.sh` (Linux con Mono, Java y Python con `cryptography`).

<a id="es-7"></a>

### Nota

**Proyecto personal de código abierto.** Puedes usar, cambiar y compartir el código gratis. Si publicas una versión modificada, también debe ser de código abierto (GPLv3 o posterior).

Sin garantía. Haz una copia de seguridad antes de guardar cosas importantes. Al desinstalar la app de Android se borran todas las notas del móvil.

[↑ Arriba](#moonvault)

---

<a id="fr"></a>

## Français

Moonvault est une application de notes privée pour Windows et Android. Tes notes sont chiffrées avec ton mot de passe et synchronisées directement entre le PC et le téléphone sur ton propre Wi‑Fi. Sans compte, sans cloud et sans serveur sur internet.

<a id="fr-1"></a>

### Fonctionnalités

* Notes chiffrées avec images sur PC et téléphone
* Synchronisation d'un clic, le serveur local ne tourne que pendant le transfert
* Historique de chaque fichier, les anciennes versions peuvent être restaurées
* Liste de personnes : tape `@` et vois tous les endroits où quelqu’un est mentionné
* Champs à copier : tape `/` et copie le contenu en un clic
* Import et export en TXT ou en paquet chiffré `.snp`
* Code de récupération et question de sécurité en cas d’oubli du mot de passe
* Mode clair et mode sombre

<a id="fr-2"></a>

### Installation

* **PC :** lance [`Moonvault.exe`](download/Moonvault.exe) (Windows 10 ou 11). Il n’est pas signé, Windows affiche donc un avertissement. Clique sur « Informations complémentaires » puis « Exécuter quand même ».
* **Téléphone :** copie [`Moonvault.apk`](download/Moonvault.apk) sur le téléphone, ouvre-le et autorise l’installation (Android 6 ou plus récent).
* Choisis le **même mot de passe** sur les deux appareils et note le code de récupération. Chaque appareil a le sien.
* L’application n’existe pour l’instant qu’en allemand.

<a id="fr-3"></a>

### Synchronisation

1. Connecte le PC et le téléphone au même Wi‑Fi.
2. Clique sur **Sync** sur le PC. L’adresse s’affiche.
3. Touche **Sync** sur le téléphone et saisis l’adresse.
4. Le serveur s’arrête après le transfert, après 3 minutes sans activité ou après 3 mots de passe erronés.

Si un fichier a changé des deux côtés, le plus récent gagne et l’autre reste dans l’historique. Autorise les **réseaux privés** si le pare-feu Windows le demande.

<a id="fr-4"></a>

### Utilisation

| Action | Comment |
| --- | --- |
| Mentionner une personne | `@` |
| Insérer un champ à copier | `/` en début de ligne ou après une espace |
| Insérer une image | Elle s’affiche sous le texte ou à côté |
| Verrouiller | Bouton **Sperren** sur le PC, le téléphone se verrouille après 2 minutes en arrière-plan |

<a id="fr-5"></a>

### Sécurité

* AES 256 (CBC) avec HMAC SHA 256, clé dérivée de ton mot de passe par PBKDF2 avec 200 000 itérations
* Notes, historique, images, personnes et données de synchronisation sont chiffrés. **Les exports TXT et le presse-papiers sont en clair.**
* La synchronisation utilise HTTP avec un contenu chiffré. Quelqu’un qui enregistre ton Wi‑Fi pourrait tester des mots de passe hors ligne. Prends une longue phrase secrète et synchronise uniquement sur ton réseau.
* Qui possède le code, la réponse de sécurité et les fichiers peut lire tes notes
* **Pas d’audit indépendant.** Pour les mots de passe et données bancaires, utilise un gestionnaire reconnu.

<a id="fr-6"></a>

### Compiler

* **PC sous Windows :** lance `pc\build.bat`.
* **APK sous Linux ou WSL :** définis ton propre mot de passe dans `KEYSTORE_PASS` et lance `android/build.sh`. Une clé de signature est créée la première fois. Garde-la bien et ne la publie jamais.
* **Tests :** `bash test/all.sh` (Linux avec Mono, Java et Python avec `cryptography`).

<a id="fr-7"></a>

### Remarque

**Projet perso open source.** Tu peux utiliser, modifier et partager le code gratuitement. Si tu publies une version modifiée, elle doit aussi rester open source (GPLv3 ou ultérieure).

Sans garantie. Fais une sauvegarde avant d’y mettre des choses importantes. Désinstaller l’application Android supprime toutes les notes du téléphone.

[↑ Haut](#moonvault)

---

<a id="zh"></a>

## 中文

Moonvault 是一款适用于 Windows 和 Android 的私密笔记应用。笔记用你的密码加密，并在自己的 Wi‑Fi 中直接在电脑和手机之间同步。无需账号、云端或互联网服务器。

<a id="zh-1"></a>

### 功能

* 电脑和手机上的加密笔记，支持图片
* 一键同步，本地服务器仅在传输期间运行
* 每个文件都有历史记录，可恢复旧版本
* 人物列表：输入 `@` 查看提到某人的所有位置
* 复制字段：输入 `/`，一键复制内容
* 以 TXT 或加密的 `.snp` 包导入和导出
* 忘记密码时可用恢复代码加安全问题
* 浅色和深色模式

<a id="zh-2"></a>

### 安装

* **电脑：** 启动 [`Moonvault.exe`](download/Moonvault.exe)（Windows 10 或 11）。文件未签名，Windows 会警告。点击“更多信息”，再点击“仍要运行”。
* **手机：** 将 [`Moonvault.apk`](download/Moonvault.apk) 复制到手机，打开并允许安装（Android 6 或更高版本）。
* 两台设备设置**相同的密码**，并记下恢复代码。每台设备的代码不同。
* 应用界面目前只有德语。

<a id="zh-3"></a>

### 同步

1. 将电脑和手机连接到同一 Wi‑Fi。
2. 在电脑上点击 **Sync**，会显示地址。
3. 在手机上点击 **Sync** 并输入地址。
4. 传输完成、3 分钟无活动或 3 次密码错误后，服务器会停止。

如果文件在两边都被修改，较新的版本生效，另一个保留在历史记录中。若 Windows 防火墙询问，请允许**专用网络**访问。

<a id="zh-4"></a>

### 使用方法

| 操作 | 方法 |
| --- | --- |
| 提及人物 | `@` |
| 插入复制字段 | 在行首或空格后输入 `/` |
| 插入图片 | 显示在文本下方或旁边 |
| 锁定 | 电脑上点击 **Sperren**，手机在后台 2 分钟后锁定 |

<a id="zh-5"></a>

### 安全性

* AES 256 (CBC) 加 HMAC SHA 256，密钥由密码经 PBKDF2 的 200,000 轮计算得出
* 笔记、历史、图片、人物和同步数据均已加密。**TXT 导出和剪贴板是明文。**
* 同步使用 HTTP，内容已加密。截获你 Wi‑Fi 流量的人可能离线尝试密码，请使用长密码短语，并只在自己的网络中同步。
* 同时拥有恢复代码、安全答案和数据文件的人可以读取笔记
* **未经独立审计。** 密码和银行信息请使用成熟的密码管理器。

<a id="zh-6"></a>

### 自行构建

* **Windows 电脑版：** 运行 `pc\build.bat`。
* **在 Linux 或 WSL 上构建 APK：** 在 `KEYSTORE_PASS` 中设置自己的密码并运行 `android/build.sh`。首次构建会生成签名密钥，请妥善保管，切勿上传。
* **测试：** `bash test/all.sh`（需要 Linux、Mono、Java 以及带 `cryptography` 的 Python）。

<a id="zh-7"></a>

### 说明

**开源爱好项目。** 你可以免费使用、修改和分享代码。若发布修改版本，也必须保持开源（GPLv3 或更高版本）。

不提供任何保证。存放重要内容前请先备份。卸载 Android 应用会删除手机上的所有笔记。

[↑ 返回顶部](#moonvault)

---

<a id="ja"></a>

## 日本語

Moonvault は Windows と Android 用のプライベートなメモアプリです。メモはパスワードで暗号化され、自分の Wi‑Fi 内で PC とスマホの間を直接同期します。アカウントもクラウドもインターネット上のサーバーも不要です。

<a id="ja-1"></a>

### 機能

* PC とスマホで使える画像付きの暗号化メモ
* ボタン一つで同期、ローカルサーバーは転送中だけ動作
* ファイルごとの履歴、古い版を復元可能
* 人物リスト：`@` を入力すると、その人が出てくる箇所を一覧表示
* コピー欄：`/` を入力し、内容をワンクリックでコピー
* TXT または暗号化された `.snp` パッケージで入出力
* パスワードを忘れたときの復元コードと秘密の質問
* ライトモードとダークモード

<a id="ja-2"></a>

### インストール

* **PC：** [`Moonvault.exe`](download/Moonvault.exe) を起動（Windows 10 または 11）。署名がないため警告が出ます。「詳細情報」から「実行」を選んでください。
* **スマホ：** [`Moonvault.apk`](download/Moonvault.apk) をコピーして開き、インストールを許可（Android 6 以降）。
* 両方の端末で**同じパスワード**を設定し、復元コードを控えてください。コードは端末ごとに異なります。
* アプリの表示は現在ドイツ語のみです。

<a id="ja-3"></a>

### 同期

1. PC とスマホを同じ Wi‑Fi に接続します。
2. PC で **Sync** をクリックすると、アドレスが表示されます。
3. スマホで **Sync** をタップし、アドレスを入力します。
4. 転送後、3 分間操作がないとき、またはパスワードを 3 回間違えるとサーバーは停止します。

両方で変更されたファイルは新しい方が優先され、もう一方は履歴に残ります。Windows ファイアウォールに聞かれたら**プライベートネットワーク**を許可してください。

<a id="ja-4"></a>

### 使い方

| 操作 | 方法 |
| --- | --- |
| 人物を入れる | `@` |
| コピー欄を入れる | 行頭または空白の後に `/` |
| 画像を入れる | テキストの下または横に表示 |
| ロック | PC は **Sperren** ボタン、スマホは 2 分間バックグラウンドでロック |

<a id="ja-5"></a>

### セキュリティ

* AES 256 (CBC) と HMAC SHA 256、鍵はパスワードから PBKDF2（200,000 回）で生成
* メモ、履歴、画像、人物、同期データは暗号化されます。**TXT の書き出しとクリップボードは平文です。**
* 同期は HTTP ですが内容は暗号化されています。Wi‑Fi を傍受した人がオフラインでパスワードを試す可能性があるため、長いパスフレーズを使い、自分のネットワークだけで同期してください。
* 復元コード、秘密の答え、データファイルをすべて持つ人はメモを読めます
* **第三者による監査は受けていません。** パスワードや銀行情報には実績のあるパスワード管理ソフトを使ってください。

<a id="ja-6"></a>

### 自分でビルド

* **Windows の PC 版：** `pc\build.bat` を実行。
* **Linux または WSL で APK：** `KEYSTORE_PASS` に自分のパスワードを設定し、`android/build.sh` を実行。初回に署名鍵が作られます。大切に保管し、絶対に公開しないでください。
* **テスト：** `bash test/all.sh`（Linux、Mono、Java、`cryptography` 入りの Python が必要）。

<a id="ja-7"></a>

### 注意

**オープンソースの趣味プロジェクトです。** コードは無料で使用、変更、共有できます。変更版を公開する場合も、オープンソースのままにしてください（GPLv3 以降）。

無保証です。大切な内容を保存する前にバックアップを取ってください。Android アプリを削除すると、スマホのメモはすべて消えます。

[↑ トップへ](#moonvault)
