namespace APIAlquilerVehiculos.Services.Email;

public record EmailQueueMessage(
    string ToEmail,
    string Subject,
    string BodyHtml,
    byte[] Pdf,
    string AttachmentFileName,
    int Intentos = 0
);