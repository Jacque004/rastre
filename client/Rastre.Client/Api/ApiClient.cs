using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rastre.Client.Api;

internal sealed class ApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    private readonly HttpClient _http;

    public ApiClient(string baseUrl)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/")
        };
    }

    public string? Token { get; private set; }
    public ApiUser? CurrentUser { get; private set; }

    public async Task<bool> HealthCheckAsync(CancellationToken ct = default)
    {
        try
        {
            var response = await _http.GetAsync("health", ct);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task LoginAsync(string login, string password, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("auth/login", new { login, password }, JsonOptions, ct);
        var payload = await ReadAsync<LoginResponse>(response, ct);
        Token = payload.Token;
        CurrentUser = payload.User;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        try
        {
            if (!string.IsNullOrEmpty(Token))
            {
                await _http.PostAsync("auth/logout", null, ct);
            }
        }
        catch
        {
            // déconnexion locale même si l'API échoue
        }
        finally
        {
            Token = null;
            CurrentUser = null;
            _http.DefaultRequestHeaders.Authorization = null;
        }
    }

    public async Task<List<CollaborateurListItem>> ListCollaborateursAsync(CollaborateurFilter? filter = null, CancellationToken ct = default)
    {
        var url = "collaborateurs" + (filter?.ToQueryString() ?? "");
        var payload = await GetAsync<DataList<CollaborateurListItem>>(url, ct);
        return payload.Data;
    }

    public async Task<(byte[] Content, string Filename)> ExportCollaborateursAsync(CollaborateurFilter? filter = null, CancellationToken ct = default)
    {
        var url = "collaborateurs/export" + (filter?.ToQueryString() ?? "");
        var response = await _http.GetAsync(url, ct);
        if (!response.IsSuccessStatusCode)
        {
            await ReadAsync<object>(response, ct);
        }
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        var filename = "rastre_collaborateurs.csv";
        var cd = response.Content.Headers.ContentDisposition?.FileName?.Trim('"');
        if (!string.IsNullOrWhiteSpace(cd))
        {
            filename = cd;
        }
        return (bytes, filename);
    }

    public async Task<AlerteContratsResponse> AlertesContratsAsync(int jours = 90, CancellationToken ct = default)
        => await GetAsync<AlerteContratsResponse>($"alertes/contrats?jours={jours}", ct);

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct = default)
        => await GetAsync<DashboardDto>("dashboard", ct);

    public async Task<CompletudeDto> GetCompletudeAsync(int collaborateurId, CancellationToken ct = default)
    {
        var payload = await GetAsync<DataOne<CompletudeDto>>($"collaborateurs/{collaborateurId}/completude", ct);
        return payload.Data;
    }

    public async Task<List<TacheDto>> ListTachesAsync(string? statut = "ouverte", CancellationToken ct = default)
    {
        var q = string.IsNullOrWhiteSpace(statut) ? "tous" : statut;
        var payload = await GetAsync<DataList<TacheDto>>($"taches?statut={Uri.EscapeDataString(q)}", ct);
        return payload.Data;
    }

    public async Task<TacheDto> SaveTacheAsync(int? id, object body, CancellationToken ct = default)
    {
        HttpResponseMessage response = id is null
            ? await _http.PostAsJsonAsync("taches", body, JsonOptions, ct)
            : await _http.PutAsJsonAsync($"taches/{id}", body, JsonOptions, ct);
        var payload = await ReadAsync<DataOne<TacheDto>>(response, ct);
        return payload.Data;
    }

    public async Task DeleteTacheAsync(int id, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"taches/{id}", ct);
        await EnsureSuccess(response, ct);
    }

    public async Task<List<UtilisateurDto>> ListGestionnairesAsync(CancellationToken ct = default)
    {
        var payload = await GetAsync<DataList<UtilisateurDto>>("referentiels/gestionnaires", ct);
        return payload.Data;
    }

    public async Task<CollaborateurDetailResponse> GetCollaborateurAsync(int id, CancellationToken ct = default)
        => await GetAsync<CollaborateurDetailResponse>($"collaborateurs/{id}", ct);

    public async Task<CollaborateurDetailResponse> SaveCollaborateurAsync(int? id, object body, CancellationToken ct = default)
    {
        HttpResponseMessage response = id is null
            ? await _http.PostAsJsonAsync("collaborateurs", body, JsonOptions, ct)
            : await _http.PutAsJsonAsync($"collaborateurs/{id}", body, JsonOptions, ct);
        return await ReadAsync<CollaborateurDetailResponse>(response, ct);
    }

    public async Task<List<ContratDto>> ListContratsAsync(int collaborateurId, CancellationToken ct = default)
    {
        var payload = await GetAsync<DataList<ContratDto>>($"collaborateurs/{collaborateurId}/contrats", ct);
        return payload.Data;
    }

    public async Task<ContratDto> SaveContratAsync(int collaborateurId, int? contratId, object body, CancellationToken ct = default)
    {
        HttpResponseMessage response = contratId is null
            ? await _http.PostAsJsonAsync($"collaborateurs/{collaborateurId}/contrats", body, JsonOptions, ct)
            : await _http.PutAsJsonAsync($"contrats/{contratId}", body, JsonOptions, ct);
        var payload = await ReadAsync<DataOne<ContratDto>>(response, ct);
        return payload.Data;
    }

    public async Task DeleteContratAsync(int contratId, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"contrats/{contratId}", ct);
        await EnsureSuccess(response, ct);
    }

    public async Task<ContratDto> RenouvelerContratAsync(int contratId, object? body = null, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync($"contrats/{contratId}/renouveler", body ?? new { duree_mois = 12 }, JsonOptions, ct);
        var payload = await ReadAsync<DataOne<ContratDto>>(response, ct);
        return payload.Data;
    }

    public async Task<List<NoteDto>> ListNotesAsync(int collaborateurId, CancellationToken ct = default)
    {
        var payload = await GetAsync<DataList<NoteDto>>($"collaborateurs/{collaborateurId}/notes", ct);
        return payload.Data;
    }

    public async Task<NoteDto> SaveNoteAsync(int collaborateurId, int? noteId, string contenu, CancellationToken ct = default)
    {
        HttpResponseMessage response = noteId is null
            ? await _http.PostAsJsonAsync($"collaborateurs/{collaborateurId}/notes", new { contenu }, JsonOptions, ct)
            : await _http.PutAsJsonAsync($"notes/{noteId}", new { contenu }, JsonOptions, ct);
        var payload = await ReadAsync<DataOne<NoteDto>>(response, ct);
        return payload.Data;
    }

    public async Task DeleteNoteAsync(int noteId, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"notes/{noteId}", ct);
        await EnsureSuccess(response, ct);
    }

    public async Task<List<DocumentDto>> ListDocumentsAsync(int collaborateurId, CancellationToken ct = default)
    {
        var payload = await GetAsync<DataList<DocumentDto>>($"collaborateurs/{collaborateurId}/documents", ct);
        return payload.Data;
    }

    public async Task<DocumentDto> UploadDocumentAsync(int collaborateurId, string filePath, string typeDoc, CancellationToken ct = default)
    {
        await using var stream = File.OpenRead(filePath);
        using var content = new MultipartFormDataContent();
        var fileContent = new StreamContent(stream);
        content.Add(fileContent, "file", Path.GetFileName(filePath));
        content.Add(new StringContent(typeDoc), "type_doc");
        var response = await _http.PostAsync($"collaborateurs/{collaborateurId}/documents", content, ct);
        var payload = await ReadAsync<DataOne<DocumentDto>>(response, ct);
        return payload.Data;
    }

    public async Task<(byte[] Content, string Filename)> DownloadDocumentAsync(int documentId, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"documents/{documentId}/download", ct);
        if (!response.IsSuccessStatusCode)
        {
            await ReadAsync<object>(response, ct);
        }
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        var name = response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? $"document_{documentId}";
        return (bytes, name);
    }

    public async Task DeleteDocumentAsync(int documentId, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"documents/{documentId}", ct);
        await EnsureSuccess(response, ct);
    }

    public async Task<List<UtilisateurDto>> ListUtilisateursAsync(CancellationToken ct = default)
    {
        var payload = await GetAsync<DataList<UtilisateurDto>>("utilisateurs", ct);
        return payload.Data;
    }

    public async Task<UtilisateurDto> CreateUtilisateurAsync(object body, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("utilisateurs", body, JsonOptions, ct);
        var payload = await ReadAsync<DataOne<UtilisateurDto>>(response, ct);
        return payload.Data;
    }

    public async Task<List<AffectationDto>> ListAffectationsAsync(int collaborateurId, CancellationToken ct = default)
    {
        var payload = await GetAsync<DataList<AffectationDto>>($"collaborateurs/{collaborateurId}/affectations", ct);
        return payload.Data;
    }

    public async Task<AffectationDto> SaveAffectationAsync(int collaborateurId, int? affectationId, object body, CancellationToken ct = default)
    {
        HttpResponseMessage response = affectationId is null
            ? await _http.PostAsJsonAsync($"collaborateurs/{collaborateurId}/affectations", body, JsonOptions, ct)
            : await _http.PutAsJsonAsync($"affectations/{affectationId}", body, JsonOptions, ct);
        var payload = await ReadAsync<DataOne<AffectationDto>>(response, ct);
        return payload.Data;
    }

    public async Task DeleteAffectationAsync(int affectationId, CancellationToken ct = default)
    {
        var response = await _http.DeleteAsync($"affectations/{affectationId}", ct);
        await EnsureSuccess(response, ct);
    }

    public async Task<List<RefItem>> SituationsFamilialesAsync(CancellationToken ct = default)
    {
        var payload = await GetAsync<DataList<RefItem>>("referentiels/situations-familiales", ct);
        return payload.Data;
    }

    public async Task<List<RefItem>> TypesContratAsync(CancellationToken ct = default)
    {
        var payload = await GetAsync<DataList<RefItem>>("referentiels/types-contrat", ct);
        return payload.Data;
    }

    public async Task<List<EntiteItem>> EntitesAsync(CancellationToken ct = default)
    {
        var payload = await GetAsync<DataList<EntiteItem>>("referentiels/entites", ct);
        return payload.Data;
    }

    private async Task<T> GetAsync<T>(string url, CancellationToken ct)
    {
        var response = await _http.GetAsync(url, ct);
        return await ReadAsync<T>(response, ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        var json = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
        {
            string message = json;
            try
            {
                var err = JsonSerializer.Deserialize<ErrorResponse>(json, JsonOptions);
                if (!string.IsNullOrWhiteSpace(err?.Error))
                {
                    message = err.Error;
                }
            }
            catch
            {
                // keep raw
            }
            throw new ApiException((int)response.StatusCode, message);
        }

        var data = JsonSerializer.Deserialize<T>(json, JsonOptions);
        if (data is null)
        {
            throw new ApiException((int)response.StatusCode, "Réponse API vide");
        }
        return data;
    }

    private static async Task EnsureSuccess(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            await ReadAsync<object>(response, ct);
        }
    }
}

internal sealed class CollaborateurFilter
{
    public string? Q { get; set; }
    public string? StatutAgent { get; set; }
    public int? TypeContratId { get; set; }
    public int? EntiteId { get; set; }
    public int? ExpireJours { get; set; }

    public string ToQueryString()
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            parts.Add("q=" + Uri.EscapeDataString(Q.Trim()));
        }
        if (!string.IsNullOrWhiteSpace(StatutAgent))
        {
            parts.Add("statut_agent=" + Uri.EscapeDataString(StatutAgent));
        }
        if (TypeContratId is > 0)
        {
            parts.Add("type_contrat_id=" + TypeContratId);
        }
        if (EntiteId is > 0)
        {
            parts.Add("entite_id=" + EntiteId);
        }
        if (ExpireJours is > 0)
        {
            parts.Add("expire_jours=" + ExpireJours);
        }
        return parts.Count == 0 ? "" : "?" + string.Join("&", parts);
    }
}

internal sealed class ApiException : Exception
{
    public int StatusCode { get; }
    public ApiException(int statusCode, string message) : base(message) => StatusCode = statusCode;
}

internal sealed class LoginResponse
{
    public string Token { get; set; } = "";
    public ApiUser User { get; set; } = new();
}

internal sealed class ApiUser
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string Role { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public bool CanWrite => Role is "admin" or "rh_carriere";
    public bool IsAdmin => Role == "admin";
}

internal sealed class UtilisateurDto
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string Role { get; set; } = "";
    public int Actif { get; set; }
}

internal sealed class ErrorResponse
{
    public string? Error { get; set; }
}

internal sealed class DataList<T>
{
    public List<T> Data { get; set; } = new();
}

internal sealed class DataOne<T>
{
    public T Data { get; set; } = default!;
}

internal sealed class CollaborateurListItem
{
    public int Id { get; set; }
    public string Matricule { get; set; } = "";
    public string StatutAgent { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string? Ville { get; set; }
    public string? Email { get; set; }
    public string? TypeContrat { get; set; }
    public string? ContratDateFin { get; set; }
    public string? Entite { get; set; }
    public int? JoursRestants { get; set; }
}

internal sealed class AlerteContratsResponse
{
    public int Jours { get; set; }
    public int Count { get; set; }
    public int ExpiresPasses { get; set; }
    public List<AlerteContratItem> Data { get; set; } = new();
}

internal sealed class AlerteContratItem
{
    public int CollaborateurId { get; set; }
    public string Matricule { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public int ContratId { get; set; }
    public string? DateFin { get; set; }
    public string? TypeContrat { get; set; }
    public int JoursRestants { get; set; }
}

internal sealed class CollaborateurDetailResponse
{
    public CollaborateurDto Data { get; set; } = new();
    public List<EnfantDto> Enfants { get; set; } = new();
    public CompletudeDto? Completude { get; set; }
}

internal sealed class CompletudeDto
{
    public int Score { get; set; }
    public int Total { get; set; }
    public int Done { get; set; }
    public List<CompletudeItemDto> Items { get; set; } = new();
}

internal sealed class CompletudeItemDto
{
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public bool Ok { get; set; }
    public string? Hint { get; set; }
}

internal sealed class DashboardDto
{
    public string? GeneratedAt { get; set; }
    public DashboardKpis Kpis { get; set; } = new();
    public List<DashboardEcheanceItem> EcheancesUrgentes { get; set; } = new();
    public List<DashboardIncompletItem> DossiersIncomplets { get; set; } = new();
    public List<TacheDto> TachesATraiter { get; set; } = new();
}

internal sealed class DashboardKpis
{
    public int EcheancesJ7 { get; set; }
    public int EcheancesJ14 { get; set; }
    public int EcheancesJ30 { get; set; }
    public int EcheancesJ90 { get; set; }
    public int ExpiresPasses { get; set; }
    public int DossiersIncomplets { get; set; }
    public int TachesRetard { get; set; }
    public int TachesAujourdhui { get; set; }
    public int Taches7j { get; set; }
}

internal sealed class DashboardEcheanceItem
{
    public int CollaborateurId { get; set; }
    public string Matricule { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public int ContratId { get; set; }
    public string? DateFin { get; set; }
    public string? TypeContrat { get; set; }
    public int JoursRestants { get; set; }
}

internal sealed class DashboardIncompletItem
{
    public int CollaborateurId { get; set; }
    public string Matricule { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string? StatutAgent { get; set; }
    public int Score { get; set; }
    public int Done { get; set; }
    public int Total { get; set; }
    public List<string> Manquants { get; set; } = new();
}

internal sealed class TacheDto
{
    public int Id { get; set; }
    public int? CollaborateurId { get; set; }
    public string Titre { get; set; } = "";
    public string? Description { get; set; }
    public string TypeTache { get; set; } = "autre";
    public string Echeance { get; set; } = "";
    public string Statut { get; set; } = "ouverte";
    public int? AssigneA { get; set; }
    public string? Matricule { get; set; }
    public string? Nom { get; set; }
    public string? Prenom { get; set; }
    public string? AssigneNom { get; set; }
    public string? AssignePrenom { get; set; }
    public int? JoursRestants { get; set; }
}

internal sealed class CollaborateurDto
{
    public int Id { get; set; }
    public string Matricule { get; set; } = "";
    public string StatutAgent { get; set; } = "contractuel";
    public string Nom { get; set; } = "";
    public string? NomUsage { get; set; }
    public string Prenom { get; set; } = "";
    public string DateNaissance { get; set; } = "";
    public string LieuNaissance { get; set; } = "";
    public string? DeptPaysNaissance { get; set; }
    public string Sexe { get; set; } = "F";
    public int? SituationFamilialeId { get; set; }
    public string? Nir { get; set; }
    public string AdresseLigne1 { get; set; } = "";
    public string? AdresseLigne2 { get; set; }
    public string CodePostal { get; set; } = "";
    public string Ville { get; set; } = "";
    public string Pays { get; set; } = "France";
    public string? Telephone { get; set; }
    public string? Email { get; set; }
    public string? PieceIdentiteType { get; set; }
    public string? PieceIdentiteNumero { get; set; }
}

internal sealed class EnfantDto
{
    public int? Id { get; set; }
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";
    public string DateNaissance { get; set; } = "";
    public string LienParente { get; set; } = "enfant";
}

internal sealed class ContratDto
{
    public int Id { get; set; }
    public int CollaborateurId { get; set; }
    public int TypeContratId { get; set; }
    public string? TypeLibelle { get; set; }
    public string DateDebut { get; set; } = "";
    public string? DateFin { get; set; }
    public string? Reference { get; set; }
    public string? Observations { get; set; }
    public int Courant { get; set; }
    public List<FonctionDto> Fonctions { get; set; } = new();
}

internal sealed class FonctionDto
{
    public int Id { get; set; }
    public string Intitule { get; set; } = "";
    public string DateDebut { get; set; } = "";
    public string? DateFin { get; set; }
}

internal sealed class AffectationDto
{
    public int Id { get; set; }
    public int CollaborateurId { get; set; }
    public int EntiteId { get; set; }
    public string? EntiteLibelle { get; set; }
    public string DateEffet { get; set; } = "";
    public string? DateFin { get; set; }
}

internal sealed class RefItem
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Libelle { get; set; } = "";
    public override string ToString() => Libelle;
}

internal sealed class EntiteItem
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Code { get; set; } = "";
    public string Libelle { get; set; } = "";
    public override string ToString() => Libelle;
}

internal sealed class NoteDto
{
    public int Id { get; set; }
    public int CollaborateurId { get; set; }
    public int? UtilisateurId { get; set; }
    public string Contenu { get; set; } = "";
    public string? CreatedAt { get; set; }
    public string? UpdatedAt { get; set; }
    public string? AuteurNom { get; set; }
    public string? AuteurPrenom { get; set; }
    public string? AuteurLogin { get; set; }
}

internal sealed class DocumentDto
{
    public int Id { get; set; }
    public int CollaborateurId { get; set; }
    public string TypeDoc { get; set; } = "autre";
    public string NomOriginal { get; set; } = "";
    public string? MimeType { get; set; }
    public int Taille { get; set; }
    public int? UploadedBy { get; set; }
    public string? CreatedAt { get; set; }
    public string? AuteurNom { get; set; }
    public string? AuteurPrenom { get; set; }
}
