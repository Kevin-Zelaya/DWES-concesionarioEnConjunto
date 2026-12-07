using APIAlquilerVehiculos.Extensions;
using APIAlquilerVehiculos.Extensions.Atributos;
using APIAlquilerVehiculos.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;

namespace APIAlquilerVehiculos.Test.Extensions.Test;

[TestFixture]
public class ValidateOficeHoursTests
{
    [Test]
    public void ValidateOficeHourAtrivute_SeConfiguraParaUsarElFiltroCorrespondiente()
    {
        var attribute = new ValidateOfficeHourAttribute();

        Assert.That(attribute.ImplementationType, Is.EqualTo(typeof(ValidateOficeHoursExtension)));
    }

    [Test]
    public async Task OnActionExecutionAsync_SinOficina_DetieneLaAccionYDevuelveBadRequest()
    {
        var repository = new Mock<IReservaRepository>();
        repository.Setup(x => x.GetOficinaById(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Oficina?)null);
        var filter = new ValidateOficeHoursExtension(repository.Object);
        var context = CrearActionContext();
        var nextInvocado = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextInvocado = true;
            return Task.FromResult(CrearActionExecutedContext(context));
        });

        Assert.Multiple(() =>
        {
            Assert.That(context.Result, Is.InstanceOf<BadRequestObjectResult>());
            Assert.That(((BadRequestObjectResult)context.Result!).Value,
                Is.EqualTo("No hay ninguna oficina en este momento"));
            Assert.That(nextInvocado, Is.False);
        });
    }

    [Test]
    public async Task OnActionExecutionAsync_OficinaCerrada_DetieneLaAccionYDevuelveBadRequest()
    {
        var repository = new Mock<IReservaRepository>();
        repository.Setup(x => x.GetOficinaById(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Oficina { Horario = CrearHorarioCerradoAhora() });
        var filter = new ValidateOficeHoursExtension(repository.Object);
        var context = CrearActionContext();
        var nextInvocado = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextInvocado = true;
            return Task.FromResult(CrearActionExecutedContext(context));
        });

        Assert.Multiple(() =>
        {
            Assert.That(context.Result, Is.InstanceOf<BadRequestObjectResult>());
            Assert.That(((BadRequestObjectResult)context.Result!).Value,
                Is.EqualTo("La oficina está cerrada"));
            Assert.That(nextInvocado, Is.False);
        });
    }

    [Test]
    public async Task OnActionExecutionAsync_OficinaAbierta_ContinuaConLaAccion()
    {
        if (DateTime.Now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            Assert.Ignore("La oficina permanece cerrada los fines de semana.");

        var repository = new Mock<IReservaRepository>();
        repository.Setup(x => x.GetOficinaById(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Oficina { Horario = CrearHorarioAbiertoAhora() });
        var filter = new ValidateOficeHoursExtension(repository.Object);
        var context = CrearActionContext();
        var nextInvocado = false;

        await filter.OnActionExecutionAsync(context, () =>
        {
            nextInvocado = true;
            return Task.FromResult(CrearActionExecutedContext(context));
        });

        Assert.Multiple(() =>
        {
            Assert.That(context.Result, Is.Null);
            Assert.That(nextInvocado, Is.True);
        });
    }

    private static ActionExecutingContext CrearActionContext()
    {
        var actionContext = new ActionContext(
            new DefaultHttpContext(),
            new RouteData(),
            new ActionDescriptor());

        return new ActionExecutingContext(
            actionContext,
            new List<IFilterMetadata>(),
            new Dictionary<string, object?>(),
            new object());
    }

    private static ActionExecutedContext CrearActionExecutedContext(
        ActionExecutingContext context) =>
        new(context, new List<IFilterMetadata>(), context.Controller)
        {
            Result = new EmptyResult()
        };

    private static string CrearHorarioCerradoAhora()
    {
        var now = TimeOnly.FromDateTime(DateTime.Now);
        var opening = now.AddHours(2);
        var closing = now.AddHours(3);

        if (opening > closing)
            return "00:00-00:01";

        return $"{opening:HH:mm}-{closing:HH:mm}";
    }

    private static string CrearHorarioAbiertoAhora()
    {
        var now = TimeOnly.FromDateTime(DateTime.Now);
        var opening = now.AddMinutes(-1);
        var closing = now.AddMinutes(10);

        if (opening > closing || now.Hour == 23 && now.Minute >= 50)
            return "00:00-23:59";

        return $"{opening:HH:mm}-{closing:HH:mm}";
    }
}
