using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Slidoo
{
    public static class LanguageCatalog
    {
        public static readonly string[] Codes = { "en", "es", "fr", "de", "pt", "id", "hi-Latn" };
        public static readonly string[] Names = { "English", "Español", "Français", "Deutsch", "Português", "Indonesia", "Hinglish" };

        // Columns: English | Spanish | French | German | Portuguese | Indonesian.
        private const string Translations = @"Language|Idioma|Langue|Sprache|Idioma|Bahasa
World|Mundo|Monde|Welt|Mundo|Dunia
Sliding World|Mundo deslizante|Monde coulissant|Schiebewelt|Mundo deslizante|Dunia geser
Rewards ready|Recompensas listas|Récompenses prêtes|Belohnungen bereit|Recompensas prontas|Hadiah siap
Unique levels completed|Niveles únicos completados|Niveaux uniques terminés|Einmalige Level abgeschlossen|Níveis únicos concluídos|Level unik selesai
Island complete|Isla completada|Île terminée|Insel fertig|Ilha concluída|Pulau selesai
Visit|Visitar|Visiter|Besuchen|Visitar|Kunjungi
Play Puzzle|Jugar puzle|Jouer au puzzle|Puzzle spielen|Jogar puzzle|Main puzzle
Reward ready|Recompensa lista|Récompense prête|Belohnung bereit|Recompensa pronta|Hadiah siap
Next reward|Próxima recompensa|Prochaine récompense|Nächste Belohnung|Próxima recompensa|Hadiah berikutnya
Claim reward|Recoger recompensa|Récupérer la récompense|Belohnung abholen|Resgatar recompensa|Ambil hadiah
Place garden here|Coloca el jardín aquí|Placer le jardin ici|Garten hier platzieren|Coloque o jardim aqui|Letakkan taman di sini
Empty|Vacío|Vide|Leer|Vazio|Kosong
Source|Origen|Source|Quelle|Origem|Sumber
Connect|Conectar|Relier|Verbinden|Conectar|Hubungkan
Destination|Destino|Destination|Ziel|Destino|Tujuan
Slide tiles to connect source and destination|Desliza para conectar origen y destino|Glissez pour relier la source à la destination|Verbinde Quelle und Ziel durch Schieben|Deslize para conectar origem e destino|Geser untuk menghubungkan sumber dan tujuan
Reset task|Reiniciar tarea|Réinitialiser|Aufgabe zurücksetzen|Reiniciar tarefa|Ulangi tugas
Your world is alive!|¡Tu mundo está vivo!|Votre monde prend vie !|Deine Welt lebt!|Seu mundo ganhou vida!|Duniamu hidup!
Island restored!|¡Isla restaurada!|Île restaurée !|Insel wiederhergestellt!|Ilha restaurada!|Pulau dipulihkan!
Celebrate again|Celebrar de nuevo|Célébrer à nouveau|Erneut feiern|Celebrar novamente|Rayakan lagi
Level 120 complete|Nivel 120 completado|Niveau 120 terminé|Level 120 abgeschlossen|Nível 120 concluído|Level 120 selesai
All nine tiles restored|Nueve piezas restauradas|Neuf cases restaurées|Alle neun Felder restauriert|Nove peças restauradas|Sembilan petak dipulihkan
Tap the empty slot to place your garden|Toca el hueco para colocar el jardín|Touchez la case vide pour placer le jardin|Tippe auf das leere Feld für den Garten|Toque no espaço vazio para colocar o jardim|Ketuk petak kosong untuk menaruh taman
Drag final tile into empty slot|Arrastra la última pieza al hueco|Glissez la dernière case dans le vide|Ziehe das letzte Feld in die Lücke|Arraste a última peça para o espaço vazio|Seret petak terakhir ke ruang kosong
Effects: reduced|Efectos: reducidos|Effets : réduits|Effekte: reduziert|Efeitos: reduzidos|Efek: dikurangi
Effects: full|Efectos: completos|Effets : complets|Effekte: vollständig|Efeitos: completos|Efek: penuh
Select the final garden tile first|Elige primero la pieza del jardín|Sélectionnez d'abord le jardin|Wähle zuerst das Gartenfeld|Selecione primeiro a peça do jardim|Pilih petak taman terlebih dahulu
Choose a tile beside the empty slot|Elige una pieza junto al hueco|Choisissez une case à côté du vide|Wähle ein Feld neben der Lücke|Escolha uma peça ao lado do espaço vazio|Pilih petak di samping ruang kosong
Drop inside the empty slot, or tap it|Suelta en el hueco o tócalo|Déposez dans la case vide ou touchez-la|In die Lücke ziehen oder darauf tippen|Solte no espaço vazio ou toque nele|Lepaskan di petak kosong atau ketuk
Finding a route...|Buscando una ruta...|Recherche d'un chemin...|Route wird gesucht...|Buscando caminho...|Mencari rute...
Slide the highlighted tile into the empty slot|Desliza la pieza resaltada al hueco|Glissez la case en surbrillance dans le vide|Schiebe das markierte Feld in die Lücke|Deslize a peça destacada para o espaço vazio|Geser petak yang disorot ke ruang kosong
Reset this task for a shorter route|Reinicia para una ruta más corta|Réinitialisez pour un chemin plus court|Für eine kürzere Route zurücksetzen|Reinicie para um caminho mais curto|Ulangi untuk rute lebih pendek
Settings|Ajustes|Paramètres|Einstellungen|Configurações|Pengaturan
Sound|Sonido|Son|Ton|Som|Suara
Music|Música|Musique|Musik|Música|Musik
Vibration|Vibración|Vibration|Vibration|Vibração|Getaran
Controls|Controles|Commandes|Steuerung|Controles|Kontrol
Control Settings|Ajustes de control|Commandes|Steuerung|Configurar controles|Pengaturan kontrol
Play|Jugar|Jouer|Spielen|Jogar|Main
Back|Volver|Retour|Zurück|Voltar|Kembali
Cancel|Cancelar|Annuler|Abbrechen|Cancelar|Batal
Save|Guardar|Enregistrer|Speichern|Salvar|Simpan
Close|Cerrar|Fermer|Schließen|Fechar|Tutup
Menu|Menú|Menu|Menü|Menu|Menu
Paused|Pausa|Pause|Pause|Pausado|Dijeda
Resume|Continuar|Reprendre|Fortsetzen|Continuar|Lanjutkan
Retry|Reintentar|Réessayer|Erneut versuchen|Tentar novamente|Coba lagi
Next|Siguiente|Suivant|Weiter|Próximo|Berikutnya
Quit Game?|¿Salir del juego?|Quitter le jeu ?|Spiel beenden?|Sair do jogo?|Keluar dari game?
Are you sure you want to quit?|¿Seguro que quieres salir?|Voulez-vous vraiment quitter ?|Möchtest du wirklich beenden?|Tem certeza de que deseja sair?|Yakin ingin keluar?
How to play|Cómo jugar|Comment jouer|Spielanleitung|Como jogar|Cara bermain
Image Collection|Colección de imágenes|Collection d'images|Bildersammlung|Coleção de imagens|Koleksi gambar
Colored|Coloreadas|Colorées|Koloriert|Coloridas|Berwarna
Unlocked|Desbloqueadas|Déverrouillées|Freigeschaltet|Desbloqueadas|Terbuka
Locked|Bloqueado|Verrouillé|Gesperrt|Bloqueado|Terkunci
Easy|Fácil|Facile|Einfach|Fácil|Mudah
Medium|Medio|Moyen|Mittel|Médio|Sedang
Hard|Difícil|Difficile|Schwer|Difícil|Sulit
Master|Maestro|Expert|Meister|Mestre|Master
Shop|Tienda|Boutique|Shop|Loja|Toko
Powerups|Potenciadores|Bonus|Hilfen|Poderes|Bantuan
Boards|Tableros|Plateaux|Spielbretter|Tabuleiros|Papan
Backgrounds|Fondos|Arrière-plans|Hintergründe|Fundos|Latar
Frames & Backgrounds|Marcos y fondos|Cadres et arrière-plans|Rahmen und Hintergründe|Molduras e fundos|Bingkai dan latar
Player Profile|Perfil del jugador|Profil du joueur|Spielerprofil|Perfil do jogador|Profil pemain
Choose avatar|Elegir avatar|Choisir un avatar|Avatar wählen|Escolher avatar|Pilih avatar
Your name|Tu nombre|Votre nom|Dein Name|Seu nome|Nama kamu
Guest|Invitado|Invité|Gast|Visitante|Tamu
Continue as Guest|Continuar como invitado|Continuer en invité|Als Gast fortfahren|Continuar como visitante|Lanjut sebagai tamu
Sign in with Google|Acceder con Google|Connexion avec Google|Mit Google anmelden|Entrar com Google|Masuk dengan Google
Sign Out|Cerrar sesión|Déconnexion|Abmelden|Sair da conta|Keluar akun
Sign Out?|¿Cerrar sesión?|Se déconnecter ?|Abmelden?|Sair da conta?|Keluar akun?
Privacy Policy|Política de privacidad|Confidentialité|Datenschutz|Política de privacidade|Kebijakan privasi
Got it|Entendido|Compris|Verstanden|Entendi|Mengerti
Leaderboard|Clasificación|Classement|Rangliste|Classificação|Papan peringkat
Online Rankings|Clasificación en línea|Classement en ligne|Online-Rangliste|Classificação online|Peringkat online
Your scores|Tus puntuaciones|Vos scores|Deine Punkte|Suas pontuações|Skor kamu
Refresh|Actualizar|Actualiser|Aktualisieren|Atualizar|Muat ulang
Achievements|Logros|Succès|Erfolge|Conquistas|Pencapaian
Challenges|Desafíos|Défis|Herausforderungen|Desafios|Tantangan
Daily missions|Misiones diarias|Missions quotidiennes|Tagesmissionen|Missões diárias|Misi harian
Weekly missions|Misiones semanales|Missions hebdomadaires|Wochenmissionen|Missões semanais|Misi mingguan
Daily Streak|Racha diaria|Série quotidienne|Tagesserie|Sequência diária|Streak harian
Free daily spin|Giro diario gratis|Tour gratuit quotidien|Täglicher Gratisdreh|Giro diário grátis|Putaran harian gratis
One free spin daily|Un giro gratis al día|Un tour gratuit par jour|Ein Gratisdreh pro Tag|Um giro grátis por dia|Satu putaran gratis per hari
Time Rush|Contra el reloj|Contre-la-montre|Zeitrennen|Contra o tempo|Balapan waktu
Move Master|Maestro de movimientos|Maître des mouvements|Zugmeister|Mestre dos movimentos|Master langkah
Memory Master|Maestro de memoria|Maître de la mémoire|Gedächtnismeister|Mestre da memória|Master memori
Puzzle Marathon|Maratón de puzles|Marathon de puzzles|Puzzle-Marathon|Maratona de puzzles|Maraton puzzle
Welcome to SLIDOO|Bienvenido a SLIDOO|Bienvenue sur SLIDOO|Willkommen bei SLIDOO|Bem-vindo ao SLIDOO|Selamat datang di SLIDOO
Level {0}|Nivel {0}|Niveau {0}|Level {0}|Nível {0}|Level {0}
Level {0} / {1}|Nivel {0} / {1}|Niveau {0} / {1}|Level {0} / {1}|Nível {0} / {1}|Level {0} / {1}
Image {0}   {1}/4|Imagen {0}   {1}/4|Image {0}   {1}/4|Bild {0}   {1}/4|Imagem {0}   {1}/4|Gambar {0}   {1}/4
Colored {0}/30|Coloreadas {0}/30|Colorées {0}/30|Koloriert {0}/30|Coloridas {0}/30|Berwarna {0}/30
Unlocked {0}/30|Desbloqueadas {0}/30|Déverrouillées {0}/30|Freigeschaltet {0}/30|Desbloqueadas {0}/30|Terbuka {0}/30
Day {0}|Día {0}|Jour {0}|Tag {0}|Dia {0}|Hari {0}
{0} coins|{0} monedas|{0} pièces|{0} Münzen|{0} moedas|{0} koin
{0} stars|{0} estrellas|{0} étoiles|{0} Sterne|{0} estrelas|{0} bintang
{0} Moves|{0} movimientos|{0} coups|{0} Züge|{0} movimentos|{0} langkah
Moves    {0}|Movimientos    {0}|Coups    {0}|Züge    {0}|Movimentos    {0}|Langkah    {0}";

        private sealed class Entry
        {
            public string[] values;
            public Regex pattern;
        }
        private static readonly Dictionary<string, string[]> Exact = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<Entry> Patterns = new List<Entry>();

        static LanguageCatalog()
        {
            foreach (string row in Translations.Split('\n'))
            {
                string[] values = row.Trim().Split('|');
                if (values.Length != 6) throw new InvalidOperationException("Invalid translation: " + row);
                string[] expanded = new string[Codes.Length];
                Array.Copy(values, expanded, values.Length);
                for (int i = values.Length; i < expanded.Length; i++)
                    expanded[i] = IndianLanguageCatalog.Translate(values[0], Codes[i]);
                values = expanded;
                Exact.Add(values[0], values);
                if (!values[0].Contains("{0}")) continue;
                string pattern = Regex.Escape(values[0]).Replace(@"\{0}", "([0-9]+)").Replace(@"\{1}", "([0-9]+)");
                Patterns.Add(new Entry { values = values, pattern = new Regex("^" + pattern + "$", RegexOptions.IgnoreCase) });
            }
        }

        public static int Index(string code)
        {
            // Migrate an earlier native-script preference to readable Hinglish.
            if (code == "hi" || code == "ta" || code == "te" || code == "or"
                || code == "as" || code == "mni-Mtei" || code == "ur") return 6;
            int index = Array.IndexOf(Codes, code);
            return index < 0 ? 0 : index;
        }

        public static bool Supports(string source)
        {
            if (string.IsNullOrWhiteSpace(source)) return false;
            if (Exact.ContainsKey(source.Trim())) return true;
            foreach (Entry entry in Patterns) if (entry.pattern.IsMatch(source.Trim())) return true;
            return false;
        }

        public static string Translate(string source, string code)
        {
            if (string.IsNullOrEmpty(source) || Index(code) == 0) return source;
            string key = source.Trim();
            if (Exact.TryGetValue(key, out string[] values)) return values[Index(code)];
            foreach (Entry entry in Patterns)
            {
                Match match = entry.pattern.Match(key);
                if (!match.Success) continue;
                string result = entry.values[Index(code)];
                for (int i = 1; i < match.Groups.Count; i++) result = result.Replace("{" + (i - 1) + "}", match.Groups[i].Value);
                return result;
            }
            return source;
        }
    }
}
