using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TickerQDemo.Domain.Entities;

namespace TickerQDemo.Infrastructure.Persistence.Configurations;

internal sealed class JobExecutionLogConfiguration : IEntityTypeConfiguration<JobExecutionLog>
{
    public void Configure(EntityTypeBuilder<JobExecutionLog> builder)
    {
        builder.ToTable("job_execution_logs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.JobName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.CorrelationId).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(2000);
        builder.HasIndex(x => new { x.JobName, x.OrderId });
        builder.HasIndex(x => x.CorrelationId);
    }
}
