using Ardalis.Specification;
using FastAndFurious.Domain.Entities;

namespace FastAndFurious.Infrastructure.Persistence.Specifications;

public sealed class VentaByIdSpec : Specification<Venta>, ISingleResultSpecification<Venta>
{
    public VentaByIdSpec(Guid id)
    {
        Query.Where(v => v.Id == id)
            .Include(v => v.Liquidacion)
            .Include(v => v.OrigenCiudad)
            .Include(v => v.DestinoCiudad);
    }
}

public sealed class VentasReportSpec : Specification<Venta>
{
    public VentasReportSpec(int page, int pageSize, long? remesa)
    {
        if (remesa.HasValue)
        {
            Query.Where(v => v.RemittanceNumber == remesa.Value);
        }

        Query.Include(v => v.Liquidacion)
            .Include(v => v.OrigenCiudad)
            .Include(v => v.DestinoCiudad)
            .OrderByDescending(v => v.SoldAtUtc)
            .ThenByDescending(v => v.RemittanceNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize);
    }
}

public sealed class VentasReportCountSpec : Specification<Venta>
{
    public VentasReportCountSpec(long? remesa)
    {
        if (remesa.HasValue)
        {
            Query.Where(v => v.RemittanceNumber == remesa.Value);
        }
    }
}
