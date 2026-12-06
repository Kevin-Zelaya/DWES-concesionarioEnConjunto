using Microsoft.AspNetCore.Mvc;

namespace APIAlquilerVehiculos.Extensions.Atributos;

public class ValidateOficeHourAtrivute() : TypeFilterAttribute(typeof(ValidateOficeHoursExtension));