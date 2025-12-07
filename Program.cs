using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BibliothequeNumerique
{
    public abstract class Document
    {
        public Guid Id { get; private set; }
        public string Titre { get; set; }
        public string Auteur { get; set; }
        public int Annee { get; set; }

        protected Document(Guid id, string titre, string auteur, int annee)
        {
            Id = id == Guid.Empty ? Guid.NewGuid() : id;
            Titre = titre;
            Auteur = auteur;
            Annee = annee;
        }

        public abstract void AfficherDetails();
    }

    public class Livre : Document
    {
        public int NombrePages { get; set; }

        public Livre(Guid id, string titre, string auteur, int annee, int nombrePages)
            : base(id, titre, auteur, annee)
        {
            NombrePages = nombrePages;
        }

        public override void AfficherDetails()
        {
            Console.WriteLine($"[LIVRE] {Titre} ({Annee}) - {Auteur} | Pages : {NombrePages} | Id : {Id}");
        }
    }

    public class Magazine : Document
    {
        public int Numero { get; set; }

        public Magazine(Guid id, string titre, string auteur, int annee, int numero)
            : base(id, titre, auteur, annee)
        {
            Numero = numero;
        }

        public override void AfficherDetails()
        {
            Console.WriteLine($"[MAGAZINE] {Titre} ({Annee}) - {Auteur} | Numéro : {Numero} | Id : {Id}");
        }
    }

    public class DocumentPDF : Document
    {
        public double TailleEnMo { get; set; }

        public DocumentPDF(Guid id, string titre, string auteur, int annee, double tailleEnMo)
            : base(id, titre, auteur, annee)
        {
            TailleEnMo = tailleEnMo;
        }

        public override void AfficherDetails()
        {
            Console.WriteLine($"[PDF] {Titre} ({Annee}) - {Auteur} | Taille : {TailleEnMo} Mo | Id : {Id}");
        }
    }

    public class DocumentNonTrouveException : Exception
    {
        public DocumentNonTrouveException(string message) : base(message) { }
    }

    public class Bibliotheque
    {
        private readonly List<Document> docs = new();

        public void AjouterDocument(Document d) => docs.Add(d);

        public void SupprimerDocument(Guid id)
        {
            var doc = docs.FirstOrDefault(d => d.Id == id);
            if (doc == null) throw new DocumentNonTrouveException($"Document {id} introuvable");
            docs.Remove(doc);
        }

        public List<Document> Rechercher(string motCle)
        {
            if (string.IsNullOrWhiteSpace(motCle)) return new List<Document>();
            motCle = motCle.Trim();
            return docs.Where(d => d.Titre.Contains(motCle, StringComparison.OrdinalIgnoreCase) ||
                                   d.Auteur.Contains(motCle, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public void AfficherTous()
        {
            if (docs.Count == 0) { Console.WriteLine("La bibliothèque est vide."); return; }
            foreach (var d in docs) d.AfficherDetails();
        }

        public void Sauvegarder(string path)
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var w = new StreamWriter(fs);
            foreach (var d in docs)
            {
                string type = d switch
                {
                    Livre => "LIVRE",
                    Magazine => "MAGAZINE",
                    DocumentPDF => "PDF",
                    _ => "?"
                };
                string spec = d switch
                {
                    Livre l => l.NombrePages.ToString(),
                    Magazine m => m.Numero.ToString(),
                    DocumentPDF p => p.TailleEnMo.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    _ => ""
                };
                string line = string.Join(";", type, d.Id.ToString(), d.Titre.Replace(";", ","), d.Auteur.Replace(";", ","), d.Annee.ToString(), spec);
                w.WriteLine(line);
            }
        }

        public void Charger(string path)
        {
            docs.Clear();
            if (!File.Exists(path)) throw new FileNotFoundException("", path);
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
            using var r = new StreamReader(fs);
            string line;
            while ((line = r.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split(';');
                if (p.Length < 6) throw new FormatException();
                string type = p[0].Trim();
                if (!Guid.TryParse(p[1], out Guid id)) throw new FormatException();
                string titre = p[2].Trim();
                string auteur = p[3].Trim();
                if (!int.TryParse(p[4], out int annee)) throw new FormatException();
                string spec = p[5].Trim();
                Document d = type.ToUpper() switch
                {
                    "LIVRE" => int.TryParse(spec, out int pages) ? new Livre(id, titre, auteur, annee, pages) : throw new FormatException(),
                    "MAGAZINE" => int.TryParse(spec, out int num) ? new Magazine(id, titre, auteur, annee, num) : throw new FormatException(),
                    "PDF" => double.TryParse(spec.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double t) ? new DocumentPDF(id, titre, auteur, annee, t) : throw new FormatException(),
                    _ => throw new FormatException()
                };
                docs.Add(d);
            }
        }
    }

    internal class Program
    {
        static string Folder = @"C:\Users\yassir\Downloads\BibliothequeNumeriqueyassir";

        static void Main(string[] args)
        {
            if (!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);

            var b = new Bibliotheque();
            bool q = false;

            while (!q)
            {
                Console.Clear();
                Console.WriteLine("1 Ajouter");
                Console.WriteLine("2 Afficher");
                Console.WriteLine("3 Rechercher");
                Console.WriteLine("4 Supprimer");
                Console.WriteLine("5 Sauvegarder");
                Console.WriteLine("6 Charger");
                Console.WriteLine("7 Quitter");
                Console.Write("Choix: ");
                string c = Console.ReadLine();
                Console.WriteLine();

                try
                {
                    switch (c)
                    {
                        case "1": Ajouter(b); break;
                        case "2": b.AfficherTous(); break;
                        case "3": Rechercher(b); break;
                        case "4": Supprimer(b); break;
                        case "5": Sauvegarder(b); break;
                        case "6": Charger(b); break;
                        case "7": q = true; break;
                        default: Console.WriteLine("Invalide"); break;
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.Message);
                }

                if (!q)
                {
                    Console.WriteLine("Press...");
                    Console.ReadKey();
                }
            }
        }

        static void Ajouter(Bibliotheque b)
        {
            Console.WriteLine("1 Livre");
            Console.WriteLine("2 Magazine");
            Console.WriteLine("3 PDF");
            Console.Write("Choix: ");
            string t = Console.ReadLine();
            Console.Write("Titre: ");
            string titre = Console.ReadLine();
            Console.Write("Auteur: ");
            string auteur = Console.ReadLine();
            int annee = LireInt("Annee: ");
            Document d = null;

            if (t == "1")
            {
                int pages = LireInt("Pages: ");
                d = new Livre(Guid.NewGuid(), titre, auteur, annee, pages);
            }
            else if (t == "2")
            {
                int num = LireInt("Numero: ");
                d = new Magazine(Guid.NewGuid(), titre, auteur, annee, num);
            }
            else if (t == "3")
            {
                double taille = LireDouble("Taille: ");
                d = new DocumentPDF(Guid.NewGuid(), titre, auteur, annee, taille);
            }

            b.AjouterDocument(d);
        }

        static void Rechercher(Bibliotheque b)
        {
            Console.Write("Mot: ");
            var r = b.Rechercher(Console.ReadLine());
            foreach (var x in r) x.AfficherDetails();
        }

        static void Supprimer(Bibliotheque b)
        {
            Console.Write("Id: ");
            if (!Guid.TryParse(Console.ReadLine(), out Guid id)) return;
            b.SupprimerDocument(id);
        }

        static void Sauvegarder(Bibliotheque b)
        {
            Console.Write("Nom du fichier: ");
            string name = Console.ReadLine();
            string path = Path.Combine(Folder, name);
            b.Sauvegarder(path);
            Console.WriteLine("Sauvegardé: " + path);
        }

        static void Charger(Bibliotheque b)
        {
            Console.Write("Nom du fichier: ");
            string name = Console.ReadLine();
            string path = Path.Combine(Folder, name);
            b.Charger(path);
            Console.WriteLine("Chargé avec succès:");
            b.AfficherTous();
        }

        static int LireInt(string m)
        {
            while (true)
            {
                Console.Write(m);
                if (int.TryParse(Console.ReadLine(), out int v)) return v;
            }
        }

        static double LireDouble(string m)
        {
            while (true)
            {
                Console.Write(m);
                if (double.TryParse(Console.ReadLine().Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double v)) return v;
            }
        }
    }
}
