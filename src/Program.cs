using BitRuisseau.Ui;
using Terminal.Gui.App;
using Terminal.Gui.Input;

Application.SetDefaultKeyBinding(Command.NextTabGroup, Bind.All(Key.Tab));
Application.SetDefaultKeyBinding(Command.PreviousTabGroup, Bind.All(Key.Tab.WithShift));

using IApplication app = Application.Create();
app.Init();

using MainPage page = new MainPage();

app.Run(page);
