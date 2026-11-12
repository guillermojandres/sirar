db = db.getSiblingDB('sirar_nosql_db');

// Agregación 1: Actividad semanal por estudiante
db.actividad_aula_virtual.aggregate([
  {
    $match: {
      estudianteId: "EST-1",
      fecha: { $gte: new Date(Date.now() - 28 * 24 * 60 * 60 * 1000) }
    }
  },
  {
    $group: {
      _id: { $isoWeek: "$fecha" },
      totalInteracciones: { $sum: 1 },
      minutosTotales: { $sum: "$duracionMin" }
    }
  },
  { $sort: { "_id": 1 } }
]);

// Agregación 2: Actividad general por módulo
db.actividad_aula_virtual.aggregate([
  {
    $group: {
      _id: "$moduloId",
      totalEventos: { $sum: 1 },
      promedioMinutosPorSesion: { $avg: "$duracionMin" }
    }
  },
  { $sort: { totalEventos: -1 } }
]);
