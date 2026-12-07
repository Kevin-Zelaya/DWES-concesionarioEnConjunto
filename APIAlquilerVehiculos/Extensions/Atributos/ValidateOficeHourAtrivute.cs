using Microsoft.AspNetCore.Mvc;

namespace APIAlquilerVehiculos.Extensions.Atributos;

public class ValidateOfficeHourAttribute() : TypeFilterAttribute(typeof(ValidateOficeHoursExtension));