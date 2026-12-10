namespace SnekGameDevKit.ScrollMenu;

public interface IScrollMenuItem;

public readonly record struct MenuItemBinding(IScrollMenuItem Item, Action OnConfirm);
