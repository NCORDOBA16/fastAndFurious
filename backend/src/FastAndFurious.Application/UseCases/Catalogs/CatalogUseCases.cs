using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using Mapster;

namespace FastAndFurious.Application.UseCases.Catalogs;

public sealed class ListarCiudadesUseCase : IUseCase<EmptyRequest, IReadOnlyList<CiudadResponse>>
{
    private readonly ICiudadRepository _ciudades;

    public ListarCiudadesUseCase(ICiudadRepository ciudades)
    {
        _ciudades = ciudades;
    }

    public async Task<IReadOnlyList<CiudadResponse>> ExecuteAsync(EmptyRequest request, CancellationToken ct)
    {
        var items = await _ciudades.ListAsync(ct);
        return items.Adapt<List<CiudadResponse>>();
    }
}

public sealed class ListarParametrosUseCase : IUseCase<EmptyRequest, ParametrosCatalogResponse>
{
    private readonly IParametrosRepository _parametros;

    public ListarParametrosUseCase(IParametrosRepository parametros)
    {
        _parametros = parametros;
    }

    public async Task<ParametrosCatalogResponse> ExecuteAsync(EmptyRequest request, CancellationToken ct)
    {
        var parametros = await _parametros.ListAsync(ct);
        var rangos = await _parametros.ListRangesAsync(ct);
        return new ParametrosCatalogResponse(
            parametros.Adapt<List<ParametroResponse>>(),
            rangos.Adapt<List<RangoValorDeclaradoResponse>>());
    }
}
