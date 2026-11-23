using SIRAR.Core.Services;

namespace SIRAR.Web.ViewModels;

public static class ImportModals
{
    public static ImportModalModel HistoricalGrades { get; } = new(
        "import-historical-grades",
        "Importar notas históricas",
        "Validación de calidad y carnet seudonimizado",
        "bi-database-up",
        "/api/ingesta",
        "/api/ingesta/plantilla",
        "/api/ingesta",
        "/reportes/ingestas/{id}",
        IngestionService.Template.Columns,
        [
            new("bi-diagram-3", "Integridad referencial"),
            new("bi-rulers", "Rangos y formatos"),
            new("bi-files", "Sin duplicados"),
            new("bi-intersect", "Sin traslape con estudiantes activos"),
            new("bi-check2-square", "Estado según nota mínima"),
            new("bi-incognito", "Carnet seudonimizado")
        ],
        [".csv", "Máximo 5 MB", "Hasta 20,000 registros"]);
}
