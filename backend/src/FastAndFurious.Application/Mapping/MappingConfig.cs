using FastAndFurious.Application.Contracts;
using FastAndFurious.Domain.Entities;
using Mapster;

namespace FastAndFurious.Application.Mapping;

public static class MappingConfig
{
    public static void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Ciudad, CiudadResponse>();
        config.NewConfig<Parametro, ParametroResponse>()
            .Map(d => d.UpdatedAtUtc, s => new DateTimeOffset(DateTime.SpecifyKind(s.UpdatedAtUtc, DateTimeKind.Utc)));
        config.NewConfig<RangoValorDeclarado, RangoValorDeclaradoResponse>();
    }
}
