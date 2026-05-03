namespace AuthAPI.Entities
{
    public interface IPublicEntity : IEntity
    {
        Guid PublicId { get; set; }
    }
}
