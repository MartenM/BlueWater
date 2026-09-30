using Bluewater.Domain.Models.Gallery;
using Bluewater.Domain.Models.Groups;
using Bluewater.Domain.Models.Mail;
using Bluewater.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Bluewater.Tests.Context;

/// <summary>
/// Guards that explicit parent-aware query filters on IAuditable entities survive the generic soft-delete
/// filter loop in <see cref="Bluewater.Infra.Context.BluewaterContext"/> (an unnamed filter replaces the previous one).
/// </summary>
public class BluewaterContextQueryFilterTests : SqliteServiceTestBase
{
    [Theory]
    [InlineData(typeof(MailingTargetCluster), "Mailing.DeletedAt")]
    [InlineData(typeof(MailingTargetGroupInstance), "UserGroupInstance.DeletedAt")]
    [InlineData(typeof(MailingRecipientLink), "MailingRecipient.DeletedAt")]
    [InlineData(typeof(Photo), "Album.DeletedAt")]
    [InlineData(typeof(PhotoTag), "Photo.Album.DeletedAt")]
    [InlineData(typeof(PhotoTitle), "Photo.Album.DeletedAt")]
    public void ExplicitParentFilter_IsKept(Type entityType, string expectedFragment)
    {
        var filter = Db.Model.FindEntityType(entityType)!.GetDeclaredQueryFilters().Single();

        filter.Expression!.ToString().ShouldContain(expectedFragment);
    }

    [Fact]
    public void PlainAuditableEntity_GetsSoftDeleteFilter()
    {
        var filter = Db.Model.FindEntityType(typeof(UserGroupCategory))!.GetDeclaredQueryFilters().Single();

        filter.Expression!.ToString().ShouldContain("DeletedAt");
    }
}
