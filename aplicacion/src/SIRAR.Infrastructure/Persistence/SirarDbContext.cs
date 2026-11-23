using Microsoft.EntityFrameworkCore;
using SIRAR.Core.Entities;

namespace SIRAR.Infrastructure.Persistence;

// database-first: tables created by postgres/*.sql
public sealed class SirarDbContext(DbContextOptions<SirarDbContext> options) : DbContext(options)
{
    public DbSet<Career> Careers => Set<Career>();
    public DbSet<StudyPlan> StudyPlans => Set<StudyPlan>();
    public DbSet<AcademicCycle> Cycles => Set<AcademicCycle>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<Prerequisite> Prerequisites => Set<Prerequisite>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<SystemParameter> Parameters => Set<SystemParameter>();
    public DbSet<AccessAudit> AccessAudits => Set<AccessAudit>();
    public DbSet<IngestionLog> IngestionLogs => Set<IngestionLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Career>(entity =>
        {
            entity.ToTable("carrera");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("carrera_id");
            entity.Property(e => e.Code).HasColumnName("codigo");
            entity.Property(e => e.Name).HasColumnName("nombre");
        });

        modelBuilder.Entity<StudyPlan>(entity =>
        {
            entity.ToTable("planestudio");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("plan_id");
            entity.Property(e => e.CareerId).HasColumnName("carrera_id");
            entity.Property(e => e.StartYear).HasColumnName("anio_inicio");
            entity.Property(e => e.Status).HasColumnName("estado");
        });

        modelBuilder.Entity<AcademicCycle>(entity =>
        {
            entity.ToTable("cicloacademico");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ciclo_id");
            entity.Property(e => e.Code).HasColumnName("codigo");
            entity.Property(e => e.StartDate).HasColumnName("fecha_inicio");
            entity.Property(e => e.EndDate).HasColumnName("fecha_fin");
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("estudiante");
            entity.HasKey(e => e.Id);
            entity.Ignore(e => e.FullName);
            entity.Property(e => e.Id).HasColumnName("estudiante_id");
            entity.Property(e => e.Carnet).HasColumnName("carnet");
            entity.Property(e => e.FirstName).HasColumnName("nombre");
            entity.Property(e => e.LastName).HasColumnName("apellido");
            entity.Property(e => e.CareerId).HasColumnName("carrera_id");
            entity.Property(e => e.Cohort).HasColumnName("cohorte");
        });

        modelBuilder.Entity<Module>(entity =>
        {
            entity.ToTable("modulo");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("modulo_id");
            entity.Property(e => e.PlanId).HasColumnName("plan_id");
            entity.Property(e => e.Code).HasColumnName("codigo");
            entity.Property(e => e.Name).HasColumnName("nombre");
            entity.Property(e => e.Credits).HasColumnName("creditos");
            entity.Property(e => e.SuggestedCycle).HasColumnName("ciclo_sugerido");
        });

        modelBuilder.Entity<Prerequisite>(entity =>
        {
            entity.ToTable("prerrequisito");
            entity.HasKey(e => new { e.ModuleId, e.PrerequisiteId });
            entity.Property(e => e.ModuleId).HasColumnName("modulo_id");
            entity.Property(e => e.PrerequisiteId).HasColumnName("prerrequisito_id");
        });

        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.ToTable("inscripcion");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("inscripcion_id");
            entity.Property(e => e.StudentId).HasColumnName("estudiante_id");
            entity.Property(e => e.ModuleId).HasColumnName("modulo_id");
            entity.Property(e => e.CycleId).HasColumnName("ciclo_id");
            entity.Property(e => e.EnrollmentDate).HasColumnName("fecha_inscripcion");
        });

        modelBuilder.Entity<Grade>(entity =>
        {
            entity.ToTable("calificacion");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("calificacion_id");
            entity.Property(e => e.EnrollmentId).HasColumnName("inscripcion_id");
            entity.Property(e => e.FinalGrade).HasColumnName("nota_final");
            entity.Property(e => e.Status).HasColumnName("estado_evaluacion");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("usuario");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("usuario_id");
            entity.Property(e => e.StudentId).HasColumnName("estudiante_id");
            entity.Property(e => e.Username).HasColumnName("username");
            entity.Property(e => e.PasswordHash).HasColumnName("password_hash");
            entity.Property(e => e.Role).HasColumnName("rol");
            entity.Property(e => e.MustChangePassword).HasColumnName("debe_cambiar_contrasena");
        });

        modelBuilder.Entity<Alert>(entity =>
        {
            entity.ToTable("alerta");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("alerta_id");
            entity.Property(e => e.StudentId).HasColumnName("estudiante_id");
            entity.Property(e => e.AlertType).HasColumnName("tipo_alerta");
            entity.Property(e => e.RiskLevel).HasColumnName("nivel_riesgo");
            entity.Property(e => e.CreatedAt).HasColumnName("fecha_generacion").HasColumnType("timestamp without time zone");
            entity.Property(e => e.Status).HasColumnName("estado");
            entity.Property(e => e.Detail).HasColumnName("detalle");
            entity.Property(e => e.ActiveRules).HasColumnName("reglas_activas");
            entity.Property(e => e.AttendedAt).HasColumnName("fecha_atencion").HasColumnType("timestamp without time zone");
            entity.Property(e => e.AttendedBy).HasColumnName("atendida_por");
            entity.Property(e => e.Notes).HasColumnName("observacion");
        });

        modelBuilder.Entity<SystemParameter>(entity =>
        {
            entity.ToTable("parametro_sistema");
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasColumnName("clave");
            entity.Property(e => e.Value).HasColumnName("valor");
            entity.Property(e => e.Description).HasColumnName("descripcion");
        });

        modelBuilder.Entity<AccessAudit>(entity =>
        {
            entity.ToTable("auditoria_acceso");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("auditoria_id");
            entity.Property(e => e.Username).HasColumnName("usuario");
            entity.Property(e => e.Action).HasColumnName("accion");
            entity.Property(e => e.Path).HasColumnName("ruta");
            entity.Property(e => e.IpAddress).HasColumnName("ip");
            entity.Property(e => e.StatusCode).HasColumnName("codigo_estado");
            entity.Property(e => e.CreatedAt).HasColumnName("fecha").HasColumnType("timestamp without time zone");
        });

        modelBuilder.Entity<IngestionLog>(entity =>
        {
            entity.ToTable("ingesta_historica");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ingesta_id");
            entity.Property(e => e.FileName).HasColumnName("nombre_archivo");
            entity.Property(e => e.Username).HasColumnName("usuario");
            entity.Property(e => e.CreatedAt).HasColumnName("fecha").HasColumnType("timestamp without time zone");
            entity.Property(e => e.TotalRows).HasColumnName("filas_totales");
            entity.Property(e => e.LoadedRows).HasColumnName("filas_cargadas");
            entity.Property(e => e.RejectedRows).HasColumnName("filas_rechazadas");
            entity.Property(e => e.TotalFacts).HasColumnName("hechos_dw");
            entity.Property(e => e.Milliseconds).HasColumnName("duracion_ms");
            entity.Property(e => e.RejectionsJson).HasColumnName("detalle_rechazos");
        });
    }
}
