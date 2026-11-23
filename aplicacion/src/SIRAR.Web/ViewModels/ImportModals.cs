using SIRAR.Core.Services;

namespace SIRAR.Web.ViewModels;

public static class ImportModals
{
    public static ImportModalModel HistoricalGrades { get; } = new(
        "import-historical-grades",
        "Importar notas históricas",
        "CSV hacia el esquema dw con validación de calidad y seudonimización",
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
            new("bi-intersect", "Sin traslape con el OLTP"),
            new("bi-check2-square", "Estado según nota mínima R2"),
            new("bi-incognito", "Carnet seudonimizado")
        ],
        [".csv", "Máximo 5 MB", "Hasta 20,000 registros"]);
}
