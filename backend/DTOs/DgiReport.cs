public record DgiReport(List<DgiDocument> Documents, List<Dictionary<string, string>> Results) { public List<DgiSignature> Signatures { get; init; } = []; }
public record DgiDocument(string Kind, string Identity, Dictionary<string, string> Fields, List<Dictionary<string, string>> Items, List<Dictionary<string, string>> References);

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<SignatureState>))]
public enum SignatureState { Verificado, Invalido, NoVerificado, NoAplicable, Ausente, PerfilNoSoportado, Indeterminado }

public record DgiSignature(string Document, int Count, string Reason)
{
    public SignatureState Structure { get; init; } = SignatureState.NoVerificado;
    public SignatureState Coverage { get; init; } = SignatureState.NoVerificado;
    public SignatureState Profile { get; init; } = SignatureState.NoVerificado;
    public string? Algorithm { get; init; }
    public SignatureState DocumentIntegrity { get; init; } = SignatureState.NoVerificado;
    public SignatureState SignatureIntegrity { get; init; } = SignatureState.NoVerificado;
    public SignatureState CertificateTime { get; init; } = SignatureState.NoVerificado;
    public SignatureState Trust => SignatureState.NoVerificado;
    public SignatureState Revocation => SignatureState.NoVerificado;
    public SignatureState SignerIdentity => SignatureState.NoVerificado;
    public SignatureState Authorization => SignatureState.NoVerificado;
}
