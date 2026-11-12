db = db.getSiblingDB('sirar_nosql_db');

print("=== [SIRAR] Generando 20,000 eventos del Aula Virtual ===");

// Crear colección con Schema Validation aplicado
db.createCollection("actividad_aula_virtual", {
  validator: {
    $jsonSchema: {
      bsonType: "object",
      required: ["estudianteId", "moduloId", "tipo", "fecha", "duracionMin"],
      properties: {
        estudianteId: { bsonType: "string", description: "Identificador del estudiante (ej. EST-1)" },
        moduloId:     { bsonType: "string", description: "Código del módulo (ej. MOD-1)" },
        tipo:         { enum: ["acceso", "entrega_tarea", "foro", "descarga_material"] },
        fecha:        { bsonType: "date" },
        duracionMin:  { bsonType: "int", minimum: 1 }
      }
    }
  },
  validationLevel: "strict",
  validationAction: "error"
});

const tiposEvento = ['acceso', 'entrega_tarea', 'foro', 'descarga_material'];
const totalEventos = 20000;
const batchSize = 5000;
let bulkOps = [];

const totalEstudiantes = 150;
const totalModulos = 24;

for (let i = 1; i <= totalEventos; i++) {
    const estudianteId = `EST-${Math.floor(Math.random() * totalEstudiantes) + 1}`;
    const moduloId = `MOD-${Math.floor(Math.random() * totalModulos) + 1}`;
    const tipo = tiposEvento[Math.floor(Math.random() * tiposEvento.length)];
    const fecha = new Date(Date.now() - Math.floor(Math.random() * 180 * 86400 * 1000));
    const duracionMin = NumberInt(Math.floor(Math.random() * 120) + 5);

    bulkOps.push({
        insertOne: {
            document: {
                estudianteId: estudianteId,
                moduloId: moduloId,
                tipo: tipo,
                fecha: fecha,
                duracionMin: duracionMin,
                creadoEn: new Date()
            }
        }
    });

    if (bulkOps.length === batchSize) {
        db.actividad_aula_virtual.bulkWrite(bulkOps);
        bulkOps = [];
        print(`Cargados ${i} / ${totalEventos} eventos...`);
    }
}

if (bulkOps.length > 0) {
    db.actividad_aula_virtual.bulkWrite(bulkOps);
}

// Índices requeridos
db.actividad_aula_virtual.createIndex({ estudianteId: 1, fecha: -1 });
db.actividad_aula_virtual.createIndex({ moduloId: 1 });

print("=== [SIRAR] Carga NoSQL finalizada con éxito ===");
