// Base Tests
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;
global using System.Text.Json;
global using Xunit;
global using Moq;
global using MediatR;
global using Microsoft.EntityFrameworkCore;
global using ErrorOr;
global using Microsoft.Data.Sqlite;

// Model & Entities
global using SmartCitySurveillance.Domain;
global using SmartCitySurveillance.Models.Options;
global using SmartCitySurveillance.UnitTests.Abstractions;
global using SmartCitySurveillance.Core.Features;
global using static SmartCitySurveillance.UnitTests.Helpers.DataSeedHelper;
global using SmartCitySurveillance.Core.Mappings;
global using SmartCitySurveillance.Core.Services;

// For Controller Tests
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Http.HttpResults;
global using Microsoft.AspNetCore.Mvc;
