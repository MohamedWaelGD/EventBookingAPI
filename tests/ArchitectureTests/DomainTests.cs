using System.Reflection;
using NetArchTest.Rules;
using Xunit;

namespace ArchitectureTests;

public class DomainTests
{
    [Fact]
    public void Domain_Projects_Should_Not_Reference_Infrastructure()
    {
        var domainAssemblies = GetModuleAssemblies("Domain");

        foreach (var assembly in domainAssemblies)
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOn("EventApp.Infrastructure")
                .GetResult();

            Assert.True(result.IsSuccessful,
                $"{assembly.GetName().Name} should not reference EventApp.Infrastructure");
        }
    }

    [Fact]
    public void Domain_Projects_Should_Not_Reference_EntityFrameworkCore()
    {
        var domainAssemblies = GetModuleAssemblies("Domain");

        foreach (var assembly in domainAssemblies)
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOn("Microsoft.EntityFrameworkCore")
                .GetResult();

            Assert.True(result.IsSuccessful,
                $"{assembly.GetName().Name} should not reference Microsoft.EntityFrameworkCore");
        }
    }

    [Fact]
    public void Domain_Projects_Should_Not_Reference_AspNetCore()
    {
        var domainAssemblies = GetModuleAssemblies("Domain");

        foreach (var assembly in domainAssemblies)
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOn("Microsoft.AspNetCore")
                .GetResult();

            Assert.True(result.IsSuccessful,
                $"{assembly.GetName().Name} should not reference Microsoft.AspNetCore");
        }
    }

    [Fact]
    public void Domain_Projects_Should_Not_Reference_StackExchange_Redis()
    {
        var domainAssemblies = GetModuleAssemblies("Domain");

        foreach (var assembly in domainAssemblies)
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOn("StackExchange.Redis")
                .GetResult();

            Assert.True(result.IsSuccessful,
                $"{assembly.GetName().Name} should not reference StackExchange.Redis");
        }
    }

    [Fact]
    public void Domain_Projects_Should_Not_Reference_RabbitMQ()
    {
        var domainAssemblies = GetModuleAssemblies("Domain");

        foreach (var assembly in domainAssemblies)
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOn("RabbitMQ")
                .GetResult();

            Assert.True(result.IsSuccessful,
                $"{assembly.GetName().Name} should not reference RabbitMQ");
        }
    }

    [Fact]
    public void Modules_Should_Not_Reference_Other_Modules_Infrastructure()
    {
        var moduleNames = new[] { "Identity", "Events", "Venues", "Bookings", "Payments", "Notifications" };
        var allLayerAssemblies = moduleNames
            .SelectMany(m => new[] { "Domain", "Application", "Infrastructure", "Api" }
                .Select(layer => TryLoadAssembly($"{m}.{layer}")))
            .Where(a => a is not null)
            .Cast<Assembly>()
            .ToList();

        foreach (var assembly in allLayerAssemblies)
        {
            var moduleName = assembly.GetName().Name!.Split('.')[0];
            var otherModules = moduleNames.Where(m => m != moduleName).ToArray();

            foreach (var otherModule in otherModules)
            {
                var result = Types.InAssembly(assembly)
                    .ShouldNot()
                    .HaveDependencyOn($"{otherModule}.Infrastructure")
                    .GetResult();

                Assert.True(result.IsSuccessful,
                    $"{assembly.GetName().Name} should not reference {otherModule}.Infrastructure");
            }
        }
    }

    [Fact]
    public void Modules_Should_Not_Reference_Other_Modules_Domain()
    {
        var moduleNames = new[] { "Identity", "Events", "Venues", "Bookings", "Payments", "Notifications" };
        var allLayerAssemblies = moduleNames
            .SelectMany(m => new[] { "Domain", "Application", "Infrastructure", "Api" }
                .Select(layer => TryLoadAssembly($"{m}.{layer}")))
            .Where(a => a is not null)
            .Cast<Assembly>()
            .ToList();

        foreach (var assembly in allLayerAssemblies)
        {
            var moduleName = assembly.GetName().Name!.Split('.')[0];
            var otherModules = moduleNames.Where(m => m != moduleName).ToArray();

            foreach (var otherModule in otherModules)
            {
                var result = Types.InAssembly(assembly)
                    .ShouldNot()
                    .HaveDependencyOn($"{otherModule}.Domain")
                    .GetResult();

                Assert.True(result.IsSuccessful,
                    $"{assembly.GetName().Name} should not reference {otherModule}.Domain");
            }
        }
    }

    private static List<Assembly> GetModuleAssemblies(string layerSuffix)
    {
        var modules = new[] { "Identity", "Events", "Venues", "Bookings", "Payments", "Notifications" };
        return modules
            .Select(m => TryLoadAssembly($"{m}.{layerSuffix}"))
            .Where(a => a is not null)
            .Cast<Assembly>()
            .ToList();
    }

    private static Assembly? TryLoadAssembly(string assemblyName)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(a => a.GetName().Name == assemblyName)
            ?? LoadAssemblyByName(assemblyName);
    }

    private static Assembly? LoadAssemblyByName(string assemblyName)
    {
        try
        {
            return Assembly.Load(assemblyName);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }
}
