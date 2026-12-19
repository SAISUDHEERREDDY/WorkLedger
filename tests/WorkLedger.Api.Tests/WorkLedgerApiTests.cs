using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace WorkLedger.Api.Tests;

public sealed class WorkLedgerApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Client_validation_and_crud_work()
    {
        await factory.ResetDatabaseAsync();
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/clients")).StatusCode);
        using var client = await factory.CreateAuthenticatedClientAsync();

        var invalid = await client.PostAsJsonAsync("/api/clients", new
        {
            name = " ", email = "not-an-email", companyName = "Acme"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var created = await client.PostAsJsonAsync("/api/clients", new
        {
            name = "  Example Client  ", email = " USER@example.com ", companyName = "Acme"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<ClientDto>();
        Assert.NotNull(body);
        Assert.Equal("Example Client", body.Name);
        Assert.Equal("user@example.com", body.Email);

        var fetched = await client.GetAsync($"/api/clients/{body.Id}");
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);

        using var otherOwner = await factory.CreateAuthenticatedClientAsync("other@example.com");
        Assert.Equal(HttpStatusCode.NotFound, (await otherOwner.GetAsync($"/api/clients/{body.Id}")).StatusCode);
        var otherOwnerClients = await otherOwner.GetFromJsonAsync<ClientDto[]>("/api/clients");
        Assert.NotNull(otherOwnerClients);
        Assert.Empty(otherOwnerClients);
    }

    [Fact]
    public async Task Login_returns_a_bearer_token_for_the_current_user()
    {
        await factory.ResetDatabaseAsync();
        using var anonymous = factory.CreateClient();
        var registration = await anonymous.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Ledger Owner", email = "login@example.com", password = "Correct-Horse-42!"
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        var login = await anonymous.PostAsJsonAsync("/api/auth/login", new
        {
            email = "LOGIN@example.com", password = "Correct-Horse-42!"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = await login.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(token);

        anonymous.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync("/api/auth/login", new
        {
            email = "login@example.com", password = "wrong-password"
        })).StatusCode);
    }

    [Fact]
    public async Task Project_and_task_lifecycle_work()
    {
        await factory.ResetDatabaseAsync();
        using var client = await factory.CreateAuthenticatedClientAsync();
        var clientResponse = await client.PostAsJsonAsync("/api/clients", new
        {
            name = "Client One", email = "one@example.com"
        });
        var clientDto = await clientResponse.Content.ReadFromJsonAsync<ClientDto>();
        Assert.NotNull(clientDto);

        var projectResponse = await client.PostAsJsonAsync("/api/projects", new
        {
            clientId = clientDto.Id, name = "Website refresh", status = "Active"
        });
        Assert.True(projectResponse.StatusCode == HttpStatusCode.Created, await projectResponse.Content.ReadAsStringAsync());
        var project = await projectResponse.Content.ReadFromJsonAsync<ProjectDto>();
        Assert.NotNull(project);

        var taskResponse = await client.PostAsJsonAsync($"/api/projects/{project.Id}/tasks", new
        {
            title = "Build landing page", status = "InProgress"
        });
        Assert.True(taskResponse.StatusCode == HttpStatusCode.Created, await taskResponse.Content.ReadAsStringAsync());
        var task = await taskResponse.Content.ReadFromJsonAsync<TaskDto>();
        Assert.NotNull(task);
        Assert.Equal(project.Id, task.ProjectId);

        var list = await client.GetFromJsonAsync<TaskDto[]>($"/api/projects/{project.Id}/tasks");
        Assert.NotNull(list);
        Assert.Single(list);
    }

    [Fact]
    public async Task Invoice_total_and_status_transitions_work()
    {
        await factory.ResetDatabaseAsync();
        using var client = await factory.CreateAuthenticatedClientAsync();
        var clientResponse = await client.PostAsJsonAsync("/api/clients", new
        {
            name = "Client One", email = "billing@example.com"
        });
        var clientDto = await clientResponse.Content.ReadFromJsonAsync<ClientDto>();
        Assert.NotNull(clientDto);

        var invoiceResponse = await client.PostAsJsonAsync("/api/invoices", new
        {
            clientId = clientDto.Id,
            invoiceNumber = "INV-2026-001",
            issueDate = "2026-01-01",
            dueDate = "2026-01-31",
            lines = new[]
            {
                new { description = "Consulting", quantity = 2.5m, unitPrice = 100m },
                new { description = "Support", quantity = 1m, unitPrice = 40m }
            }
        });
        Assert.True(invoiceResponse.StatusCode == HttpStatusCode.Created, await invoiceResponse.Content.ReadAsStringAsync());
        var invoice = await invoiceResponse.Content.ReadFromJsonAsync<InvoiceDto>();
        Assert.NotNull(invoice);
        Assert.Equal(290m, invoice.Total);

        var sent = await client.PutAsJsonAsync($"/api/invoices/{invoice.Id}/status", new { status = "Sent" });
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        var paid = await client.PutAsJsonAsync($"/api/invoices/{invoice.Id}/status", new { status = "Paid" });
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);

        var invalidTransition = await client.PutAsJsonAsync($"/api/invoices/{invoice.Id}/status", new { status = "Draft" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidTransition.StatusCode);
    }

    private sealed record ClientDto(Guid Id, string Name, string Email);
    private sealed record TokenDto(string AccessToken);
    private sealed record ProjectDto(Guid Id, Guid ClientId, string Name);
    private sealed record TaskDto(Guid Id, Guid ProjectId, string Title);
    private sealed record InvoiceDto(Guid Id, decimal Total);
}
