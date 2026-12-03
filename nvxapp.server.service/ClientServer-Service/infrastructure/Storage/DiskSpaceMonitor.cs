using Microsoft.Extensions.Configuration;
using nvxapp.server.service.Helpers;

namespace nvxapp.server.service.ClientServer_Service.Infrastructure.Storage
{
    /// <summary>Spazio di un volume (disco o partizione) su cui il server scrive file.</summary>
    public class DiskVolumeInfo
    {
        /// <summary>cartella misurata (file degli applicativi o export dei job)</summary>
        public string Path { get; set; } = string.Empty;
        public long TotalBytes { get; set; }
        public long FreeBytes { get; set; }
        public double UsedPercent => TotalBytes <= 0 ? 0 : 100.0 * (TotalBytes - FreeBytes) / TotalBytes;
    }

    /*
     Misura lo spazio libero dei volumi dove il server scrive i file (BETA53, ANALISI_INFRASTRUCTURE_LICENZE.md §5.5):
     la cartella dei file degli applicativi (FileStorage:Root, come FileSystemFileStorage) e quella degli export dei job (NVXSystem.ExportFolder).
     Un volume condiviso da piu' cartelle si conta una volta. Un errore di lettura (volume non disponibile) salta quella cartella: non blocca il server.
    */
    public interface IDiskSpaceMonitor
    {
        /// <summary>un elemento per volume distinto</summary>
        IReadOnlyList<DiskVolumeInfo> Measure();
        /// <summary>il volume piu' occupato (null se nessuno e' misurabile)</summary>
        DiskVolumeInfo? Worst();
    }

    public class DiskSpaceMonitor : IDiskSpaceMonitor
    {
        private readonly IConfiguration _configuration;

        public DiskSpaceMonitor(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IReadOnlyList<DiskVolumeInfo> Measure()
        {
            var root = _configuration["FileStorage:Root"];
            var cartelle = new[]
            {
                Path.GetFullPath(string.IsNullOrWhiteSpace(root) ? Path.Combine(AppContext.BaseDirectory, "Files") : root),
                NVXSystem.ExportFolder
            };

            var risultato = new List<DiskVolumeInfo>();
            var gia = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var cartella in cartelle)
            {
                try
                {
                    // la cartella dei file puo' non esistere ancora: si misura il primo livello esistente sopra di lei
                    var esistente = cartella;
                    while (!Directory.Exists(esistente) && Path.GetDirectoryName(esistente) is { Length: > 0 } padre)
                        esistente = padre;
                    // Windows: la radice del disco; Linux (Docker): lo spazio del punto di montaggio che contiene la cartella
                    var nome = OperatingSystem.IsWindows() ? Path.GetPathRoot(esistente)! : esistente;
                    var drive = new DriveInfo(nome);
                    if (!drive.IsReady)
                        continue;
                    // volume gia' contato: stessa radice (Windows) o stessa dimensione totale e libera (Linux, dove il nome e' la cartella)
                    var chiave = OperatingSystem.IsWindows() ? nome : $"{drive.TotalSize}:{drive.AvailableFreeSpace}";
                    if (!gia.Add(chiave))
                        continue;
                    risultato.Add(new DiskVolumeInfo { Path = cartella, TotalBytes = drive.TotalSize, FreeBytes = drive.AvailableFreeSpace });
                }
                catch (Exception)
                {
                    // volume non leggibile: si salta
                }
            }
            return risultato;
        }

        public DiskVolumeInfo? Worst() => Measure().OrderByDescending(x => x.UsedPercent).FirstOrDefault();
    }
}
