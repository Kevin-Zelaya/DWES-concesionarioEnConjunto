using APIAlquilerVehiculos.GraphQL.Dtos;
using HotChocolate.Types;

namespace APIAlquilerVehiculos.GraphQL.Types;

/// <summary>
/// ObjectTypes del esquema GraphQL de administración.
/// Solo renombran los DTOs para que el esquema sea limpio (sin sufijo Dto)
/// y añaden descripciones para la documentación automática.
/// </summary>
public class VehiculoAdminType : ObjectType<VehiculoAdminDto>
{
    protected override void Configure(IObjectTypeDescriptor<VehiculoAdminDto> descriptor)
    {
        descriptor.Name("VehiculoAdmin");
        descriptor.Description("Vehículo en la vista de administración");
    }
}

public class ClienteAdminType : ObjectType<ClienteAdminDto>
{
    protected override void Configure(IObjectTypeDescriptor<ClienteAdminDto> descriptor)
    {
        descriptor.Name("ClienteAdmin");
        descriptor.Description("Cliente en la vista de administración");
    }
}

public class LineaReservaAdminType : ObjectType<LineaReservaAdminDto>
{
    protected override void Configure(IObjectTypeDescriptor<LineaReservaAdminDto> descriptor)
    {
        descriptor.Name("LineaReservaAdmin");
        descriptor.Description("Línea de una reserva en la vista de administración");
    }
}

public class PagoAdminType : ObjectType<PagoAdminDto>
{
    protected override void Configure(IObjectTypeDescriptor<PagoAdminDto> descriptor)
    {
        descriptor.Name("PagoAdmin");
        descriptor.Description("Pago de una reserva en la vista de administración");
    }
}

public class ReservaAdminType : ObjectType<ReservaAdminDto>
{
    protected override void Configure(IObjectTypeDescriptor<ReservaAdminDto> descriptor)
    {
        descriptor.Name("ReservaAdmin");
        descriptor.Description("Reserva en la vista de administración");
    }
}

public class VehiculoMantenimientoType : ObjectType<VehiculoMantenimientoDto>
{
    protected override void Configure(IObjectTypeDescriptor<VehiculoMantenimientoDto> descriptor)
    {
        descriptor.Name("VehiculoMantenimiento");
        descriptor.Description("Vehículo en mantenimiento con la fecha de entrada del parte de taller");
    }
}

public class FacturacionCategoriaMesType : ObjectType<FacturacionCategoriaMesDto>
{
    protected override void Configure(IObjectTypeDescriptor<FacturacionCategoriaMesDto> descriptor)
    {
        descriptor.Name("FacturacionCategoriaMes");
        descriptor.Description("Facturación agrupada por categoría de vehículo y mes");
    }
}
