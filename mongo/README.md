# Módulo MongoDB NoSQL - SIRAR

Almacén documental de eventos de interacción del aula virtual. Genera 20,000 eventos sintéticos para evaluación de la Regla de Alerta R6.

## Archivos

| Archivo | Descripción |
|---|---|
| `docker-compose.yml` | Despliegue standalone de MongoDB 7.0 |
| `seed_nosql_events.js` | Generador de 20,000 eventos con schema validation y bulk write |
| `aggregations.js` | 2 pipelines de agregación (actividad semanal por estudiante, actividad por módulo) |
| `schema_validation.json` | Referencia documental del JSON Schema aplicado a la colección |

## Arranque Rápido

1. **Iniciar el servidor MongoDB:**
   ```bash
   cd mongo
   docker-compose up -d
   ```

2. **Verificar la inserción de los 20,000 eventos:**
   ```bash
   docker exec -it mongo-standalone-container mongosh -u admin -p admin_secret --eval "db.getSiblingDB('sirar_nosql_db').actividad_aula_virtual.countDocuments()"
   ```

3. **Ejecutar las agregaciones de prueba:**
   ```bash
   docker exec -it mongo-standalone-container mongosh -u admin -p admin_secret --authenticationDatabase admin sirar_nosql_db < aggregations.js
   ```
   **Alternativa para PowerShell** (no soporta `<`):
   ```powershell
   Get-Content aggregations.js | docker exec -i mongo-standalone-container mongosh -u admin -p admin_secret --authenticationDatabase admin sirar_nosql_db
   ```
