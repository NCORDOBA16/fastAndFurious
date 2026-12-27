using FastAndFurious.Domain.Entities;

namespace FastAndFurious.Infrastructure.Seed;

public static class SeedCatalog
{
    public const string DefaultUserName = "operador";
    public const string DefaultPassword = "Operador.2026!";

    public static readonly IReadOnlyList<Ciudad> Ciudades =
    [
        City("91001", "Leticia", "Amazonas"),
        City("05001", "Medellín", "Antioquia"),
        City("81001", "Arauca", "Arauca"),
        City("08001", "Barranquilla", "Atlántico"),
        City("13001", "Cartagena", "Bolívar"),
        City("15001", "Tunja", "Boyacá"),
        City("17001", "Manizales", "Caldas"),
        City("18001", "Florencia", "Caquetá"),
        City("85001", "Yopal", "Casanare"),
        City("19001", "Popayán", "Cauca"),
        City("20001", "Valledupar", "Cesar"),
        City("27001", "Quibdó", "Chocó"),
        City("23001", "Montería", "Córdoba"),
        City("11001", "Bogotá", "Bogotá D.C."),
        City("94001", "Inírida", "Guainía"),
        City("95001", "San José del Guaviare", "Guaviare"),
        City("41001", "Neiva", "Huila"),
        City("44001", "Riohacha", "La Guajira"),
        City("47001", "Santa Marta", "Magdalena"),
        City("50001", "Villavicencio", "Meta"),
        City("52001", "Pasto", "Nariño"),
        City("54001", "Cúcuta", "Norte de Santander"),
        City("86001", "Mocoa", "Putumayo"),
        City("63001", "Armenia", "Quindío"),
        City("66001", "Pereira", "Risaralda"),
        City("88001", "San Andrés", "San Andrés"),
        City("68001", "Bucaramanga", "Santander"),
        City("70001", "Sincelejo", "Sucre"),
        City("73001", "Ibagué", "Tolima"),
        City("76001", "Cali", "Valle del Cauca"),
        City("97001", "Mitú", "Vaupés"),
        City("99001", "Puerto Carreño", "Vichada")
    ];

    public static readonly IReadOnlyDictionary<string, decimal> Parametros = new Dictionary<string, decimal>
    {
        ["TarifaBase"] = 45000m,
        ["PesoBaseKg"] = 5m,
        ["ValorKgAdicional"] = 2000m,
        ["TopeValorDeclarado"] = 1500000m,
        ["TopeVolumenM3"] = 1.2m,
        ["IvaTasa"] = 0.19m
    };

    public static readonly IReadOnlyList<(decimal MinExclusive, decimal MaxInclusive, decimal Rate)> Rangos =
    [
        (0m, 100000m, 0.010m),
        (100000m, 500000m, 0.015m),
        (500000m, 750000m, 0.025m),
        (750000m, 1000000m, 0.030m),
        (1000000m, 1500000m, 0.040m)
    ];

    public static readonly IReadOnlyList<string> RequiredParameterKeys = Parametros.Keys.ToArray();

    private static Ciudad City(string codigo, string nombre, string departamento) => new()
    {
        Codigo = codigo,
        Nombre = nombre,
        Departamento = departamento
    };
}
