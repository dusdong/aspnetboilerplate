using Abp.AutoMapper;
using Abp.Modules;
using AutoMapper;
using AutoMapper.EquivalencyExpression;

namespace Unified.Mapping.Tests;

[DependsOn(typeof(AbpAutoMapperModule))]
public sealed class MappingModule : AbpModule
{
    public override void PreInitialize() => Configuration.BackgroundJobs.IsJobExecutionEnabled = false;

    public override void Initialize()
    {
        Configuration.Modules.AbpAutoMapper().Configurators.Add(cfg =>
        {
            cfg.AddMaps(typeof(MappingModule).Assembly);
            cfg.AddCollectionMappers();
        });
    }
}

public sealed class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Customer, Summary>().ForMember(x => x.Label, m => m.MapFrom(x => x.Name));
        CreateMap<Node, NodeView>().MaxDepth(2);
        CreateMap<Entry, EntryView>().Include<Special, SpecialView>().MaxDepth(2);
        CreateMap<Special, SpecialView>();
    }
}

[AutoMapTo(typeof(Customer))]
public sealed class Edit
{
    [AutoMapKey]
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public bool IsActive { get; init; }
}

public sealed class Customer
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; }
}

public sealed class Summary
{
    public int Id { get; set; }
    public string Label { get; set; } = "";
}

public record Node(int Id, Node? Child);
public record NodeView(int Id, NodeView? Child);

public class Entry
{
    public int Id { get; set; }
    public Entry? Child { get; set; }
}

public class EntryView
{
    public int Id { get; set; }
    public EntryView? Child { get; set; }
}

public sealed class Special : Entry { }
public sealed class SpecialView : EntryView { }
