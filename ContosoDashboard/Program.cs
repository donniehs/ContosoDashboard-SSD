using Microsoft.EntityFrameworkCore;
using ContosoDashboard.Data;
using ContosoDashboard.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;

var builder = WebApplication.CreateBuilder(args);

var documentStorageRoot = builder.Configuration["DocumentStorage:RootPath"] ?? "AppData/uploads";
var documentStorageAbsolutePath = Path.GetFullPath(documentStorageRoot, builder.Environment.ContentRootPath);
Directory.CreateDirectory(documentStorageAbsolutePath);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Add authentication state provider for Blazor
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();

// Configure Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configure Mock Authentication (Cookie-based for training purposes)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/logout";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

// Add authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Employee", policy => policy.RequireRole("Employee", "TeamLead", "ProjectManager", "Administrator"));
    options.AddPolicy("TeamLead", policy => policy.RequireRole("TeamLead", "ProjectManager", "Administrator"));
    options.AddPolicy("ProjectManager", policy => policy.RequireRole("ProjectManager", "Administrator"));
    options.AddPolicy("Administrator", policy => policy.RequireRole("Administrator"));
});

// Register application services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddScoped<IDocumentScanner, MockDocumentScanner>();
builder.Services.AddScoped<IDocumentService, DocumentService>();

// Add HttpContextAccessor for accessing user claims
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Initialize database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        context.Database.EnsureCreated(); // Creates the baseline database for a new training installation.

        // EnsureCreated does not update an existing database. Add document tables for databases
        // that were created before the document feature was added.
        context.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS "Documents" (
                "DocumentId" INTEGER NOT NULL CONSTRAINT "PK_Documents" PRIMARY KEY AUTOINCREMENT,
                "Title" TEXT NOT NULL,
                "Description" TEXT NULL,
                "Category" TEXT NOT NULL,
                "Tags" TEXT NULL,
                "OriginalFileName" TEXT NOT NULL,
                "FilePath" TEXT NOT NULL,
                "FileType" TEXT NOT NULL,
                "FileSize" INTEGER NOT NULL,
                "UploadedByUserId" INTEGER NOT NULL,
                "ProjectId" INTEGER NULL,
                "CreatedTaskId" INTEGER NULL,
                "UploadedDate" TEXT NOT NULL,
                "UpdatedDate" TEXT NOT NULL,
                CONSTRAINT "FK_Documents_Projects_ProjectId" FOREIGN KEY ("ProjectId") REFERENCES "Projects" ("ProjectId") ON DELETE SET NULL,
                CONSTRAINT "FK_Documents_Tasks_CreatedTaskId" FOREIGN KEY ("CreatedTaskId") REFERENCES "Tasks" ("TaskId") ON DELETE SET NULL,
                CONSTRAINT "FK_Documents_Users_UploadedByUserId" FOREIGN KEY ("UploadedByUserId") REFERENCES "Users" ("UserId") ON DELETE RESTRICT
            );
            """);

        context.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS "DocumentShares" (
                "DocumentShareId" INTEGER NOT NULL CONSTRAINT "PK_DocumentShares" PRIMARY KEY AUTOINCREMENT,
                "DocumentId" INTEGER NOT NULL,
                "RecipientUserId" INTEGER NULL,
                "ProjectId" INTEGER NULL,
                "SharedByUserId" INTEGER NOT NULL,
                "SharedDate" TEXT NOT NULL,
                "IsActive" INTEGER NOT NULL,
                CONSTRAINT "FK_DocumentShares_Documents_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "Documents" ("DocumentId") ON DELETE CASCADE,
                CONSTRAINT "FK_DocumentShares_Projects_ProjectId" FOREIGN KEY ("ProjectId") REFERENCES "Projects" ("ProjectId") ON DELETE CASCADE,
                CONSTRAINT "FK_DocumentShares_Users_RecipientUserId" FOREIGN KEY ("RecipientUserId") REFERENCES "Users" ("UserId") ON DELETE CASCADE,
                CONSTRAINT "FK_DocumentShares_Users_SharedByUserId" FOREIGN KEY ("SharedByUserId") REFERENCES "Users" ("UserId") ON DELETE RESTRICT
            );
            """);

        context.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS "DocumentActivities" (
                "DocumentActivityId" INTEGER NOT NULL CONSTRAINT "PK_DocumentActivities" PRIMARY KEY AUTOINCREMENT,
                "DocumentId" INTEGER NULL,
                "ActorUserId" INTEGER NOT NULL,
                "Action" TEXT NOT NULL,
                "Details" TEXT NULL,
                "ActivityDate" TEXT NOT NULL,
                CONSTRAINT "FK_DocumentActivities_Documents_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "Documents" ("DocumentId") ON DELETE SET NULL,
                CONSTRAINT "FK_DocumentActivities_Users_ActorUserId" FOREIGN KEY ("ActorUserId") REFERENCES "Users" ("UserId") ON DELETE RESTRICT
            );
            """);

        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_Documents_CreatedTaskId\" ON \"Documents\" (\"CreatedTaskId\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_Documents_ProjectId\" ON \"Documents\" (\"ProjectId\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_Documents_UploadedByUserId\" ON \"Documents\" (\"UploadedByUserId\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_Documents_UploadedDate\" ON \"Documents\" (\"UploadedDate\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_DocumentShares_DocumentId_IsActive\" ON \"DocumentShares\" (\"DocumentId\", \"IsActive\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_DocumentShares_ProjectId\" ON \"DocumentShares\" (\"ProjectId\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_DocumentShares_RecipientUserId\" ON \"DocumentShares\" (\"RecipientUserId\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_DocumentShares_SharedByUserId\" ON \"DocumentShares\" (\"SharedByUserId\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_DocumentActivities_ActivityDate\" ON \"DocumentActivities\" (\"ActivityDate\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_DocumentActivities_ActorUserId\" ON \"DocumentActivities\" (\"ActorUserId\")");
        context.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS \"IX_DocumentActivities_DocumentId\" ON \"DocumentActivities\" (\"DocumentId\")");
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred creating the database.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    // Use HSTS even in development for training purposes
    app.UseHsts();
}

// Add security headers
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    
    // Content Security Policy for Blazor Server
    context.Response.Headers["Content-Security-Policy"] = 
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline' 'unsafe-eval' https://cdn.jsdelivr.net; " +
        "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net; " +
        "font-src 'self' https://cdn.jsdelivr.net; " +
        "img-src 'self' data: https:; " +
        "connect-src 'self' wss: ws:;";
    
    await next();
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Enable authentication and authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
