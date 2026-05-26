using OCR.Helpers;
using OCR.Repositories;
using OCR.Services;

var builder = WebApplication.CreateBuilder(args);

/* ================= CONTROLLERS ================= */

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

/* ================= CORS ================= */

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact",
        policy =>
        {
            policy
                .WithOrigins(
                    "http://localhost:3000"// React CRA

                )
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
});

/* ================= HTTP CLIENT ================= */

// HttpClient for Groq
builder.Services.AddHttpClient<LlmService>();
builder.Services.AddHttpClient<HttpHelper>();

/* ================= SERVICES ================= */

// Upload API services
builder.Services.AddScoped<PdfService>(sp =>
    new PdfService(sp.GetRequiredService<IWebHostEnvironment>()));

builder.Services.AddScoped<BedrockService>();
builder.Services.AddScoped<LlmService>();
builder.Services.AddScoped<RagService>();
builder.Services.AddScoped<PromptService>();
builder.Services.AddScoped<RetrievalService>();

// Ask API services
builder.Services.AddScoped<ChatService>();

/* ================= REPOSITORIES ================= */

// Mongo repositories
builder.Services.AddSingleton<MongoRepository>();
builder.Services.AddSingleton<VectorRepository>();

/* ================= HELPERS ================= */

builder.Services.AddSingleton<TextChunkHelper>();

var app = builder.Build();

/* ================= SWAGGER ================= */

app.UseSwagger();
app.UseSwaggerUI();

/* ================= MIDDLEWARE ================= */

app.UseHttpsRedirection();

/* ================= CORS ================= */

app.UseCors("AllowReact");

app.UseAuthorization();

/* ================= MAP CONTROLLERS ================= */

app.MapControllers();

app.Run();