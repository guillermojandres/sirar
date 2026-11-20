db = db.getSiblingDB('sirar_nosql_db');

print("=== [SIRAR] Generando 20,000 eventos del Aula Virtual ===");

// collection with schema validation
db.createCollection("actividad_aula_virtual", {
  validator: {
    $jsonSchema: {
      bsonType: "object",
      required: ["estudianteId", "moduloId", "tipo", "fecha", "duracionMin"],
      properties: {
        estudianteId: { bsonType: "string", description: "Identificador del estudiante: EST-{estudiante_id} (ej. EST-1)" },
        moduloId:     { bsonType: "string", description: "Código oficial del módulo (ej. COIDS0104)" },
        tipo:         { enum: ["acceso", "entrega_tarea", "foro", "descarga_material"] },
        fecha:        { bsonType: "date" },
        duracionMin:  { bsonType: "int", minimum: 1 }
      }
    }
  },
  validationLevel: "strict",
  validationAction: "error"
});

// deterministic prng: same events on every deploy (dates stay relative to now)
let seed = 2026;
function random() {
  seed = (seed + 0x6D2B79F5) | 0;
  let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
  t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
}
const between = (min, max) => min + Math.floor(random() * (max - min + 1));

// real study plan codes by suggested cycle (same as postgres/04_seed_oltp.sql)
const modulesByCycle = {
  1: ["COIDS0104", "COIDS0204", "COIDS0304", "COIDS0404", "COIDS0504"],
  2: ["COIDS0604", "COIDS0704", "COIDS0804", "COIDS0904", "COIDS1004"],
  3: ["COIDS1104", "COIDS1204", "COIDS1304", "COIDS1404"],
  4: ["COIDS1504", "COIDS1604", "COIDS1704", "COIDS1804"],
  5: ["COIDS1904", "COIDS2004", "COIDS2104", "COIDS2204"],
  6: ["COIDS2304", "COIDS2404", "COIDS2504", "COIDS2604", "COIDS2704"],
  7: ["COIDS2804", "COIDS2904", "COIDS3004", "COIDS3104"],
  8: ["COIDS3204", "COIDS3304", "COIDS3404", "COIDS3504", "COIDS3604"]
};

// same profile rule as the postgres seed: (estudiante_id * 37) % 100
function profileOf(studentId) {
  const bucket = (studentId * 37) % 100;
  if (bucket < 30) return "DESTACADO";
  if (bucket < 75) return "REGULAR";
  return "RIESGO";
}

// ids 1-60 cohort 2023, 61-140 cohort 2024, 141-200 cohort 2025 (insertion order)
function currentCycleOf(studentId) {
  if (studentId <= 60) return 8;
  if (studentId <= 140) return 6;
  return 4;
}

// low activity in the last 4 weeks triggers rule R6
function isLowActivity(studentId, profile) {
  return (profile === "RIESGO" && studentId % 2 === 0) || (profile === "REGULAR" && studentId % 15 === 0);
}

function pickType() {
  const r = random();
  if (r < 0.50) return "acceso";
  if (r < 0.70) return "descarga_material";
  if (r < 0.85) return "entrega_tarea";
  return "foro";
}

const totalEstudiantes = 200;
const totalEventos = 20000;
const dayMs = 86400 * 1000;
const now = Date.now();

const students = [];
for (let id = 1; id <= totalEstudiantes; id++) {
  const profile = profileOf(id);
  const cycle = currentCycleOf(id);
  const modules = (modulesByCycle[cycle - 1] || []).concat(modulesByCycle[cycle]);
  students.push({ id, profile, modules, lowActivity: isLowActivity(id, profile) });
}

function buildEvent(student, daysAgoMin, daysAgoMax, minMinutes, maxMinutes) {
  const daysAgo = daysAgoMin + random() * (daysAgoMax - daysAgoMin);
  return {
    estudianteId: `EST-${student.id}`,
    moduloId: student.modules[between(0, student.modules.length - 1)],
    tipo: pickType(),
    fecha: new Date(now - Math.floor(daysAgo * dayMs)),
    duracionMin: NumberInt(between(minMinutes, maxMinutes)),
    creadoEn: new Date()
  };
}

const events = [];

// last 4 weeks: steady activity, or almost none for low-activity students
for (const student of students) {
  for (let week = 0; week < 4; week++) {
    const count = student.lowActivity ? between(0, 1) : between(4, 7);
    for (let i = 0; i < count; i++) {
      events.push(student.lowActivity
        ? buildEvent(student, week * 7, week * 7 + 7, 3, 12)
        : buildEvent(student, week * 7, week * 7 + 7, 20, 75));
    }
  }
}

// weeks 5 to 16: fill up to exactly 20,000 events
const olderCount = totalEventos - events.length;
for (let i = 0; i < olderCount; i++) {
  const student = students[between(0, students.length - 1)];
  events.push(buildEvent(student, 28, 112, 10, 90));
}

const batchSize = 5000;
for (let i = 0; i < events.length; i += batchSize) {
  const bulkOps = events.slice(i, i + batchSize).map(document => ({ insertOne: { document } }));
  db.actividad_aula_virtual.bulkWrite(bulkOps);
  print(`Cargados ${Math.min(i + batchSize, events.length)} / ${totalEventos} eventos...`);
}

// indexes for rule R6 and module activity
db.actividad_aula_virtual.createIndex({ estudianteId: 1, fecha: -1 });
db.actividad_aula_virtual.createIndex({ moduloId: 1 });

print("=== [SIRAR] Carga NoSQL finalizada con éxito ===");
