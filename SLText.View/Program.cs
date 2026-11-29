using SLText.Core.Documents;
using SLText.Core.Engine;
using SLText.View.Services;
using SLText.View.UI;

string? fileToOpen = args.Length > 0 ? args[0] : null;

var fileSystem = new SystemFileSystem();
var documentFactory = new DocumentFactory(fileSystem);
var documents = new DocumentManager();

EditorDocument initial;
try { initial = documentFactory.Create(fileToOpen); }
catch (Exception) { initial = documentFactory.Create(null); }  // arquivo ilegível: abre vazio
documents.Add(initial);

WindowManager windowManager = null!;
InputHandler input = null!;

Action<string?, bool> onFileAction = (path, isOpening) => {
    if (path != null) 
    {
        input.UpdateLastDirectory(path);
    }
    if (isOpening) {
        windowManager.SetCurrentFile(path); 
    } else {
        windowManager.OnSaveSuccess(path);
    }
};

input = new InputHandler(
    documents,
    new NativeDialogService(),
    fileSystem,
    new SystemClipboard(),
    onFileAction,
    () => windowManager.OpenSearch()
);

windowManager = new WindowManager(documents, documentFactory, input);

windowManager.Run();
