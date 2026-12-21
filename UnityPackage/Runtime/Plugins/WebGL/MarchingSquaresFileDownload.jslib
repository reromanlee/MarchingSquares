mergeInto(LibraryManager.library, {
  MarchingSquares_DownloadFile: function (dataPtr, length, fileNamePtr, mimeTypePtr) {
    var fileName = UTF8ToString(fileNamePtr);
    var mimeType = UTF8ToString(mimeTypePtr);
    var bytes = new Uint8Array(HEAPU8.buffer, dataPtr, length);
    var copy = new Uint8Array(bytes);
    var blob = new Blob([copy], { type: mimeType });
    var url = URL.createObjectURL(blob);
    var anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = fileName;
    anchor.style.display = "none";
    document.body.appendChild(anchor);
    anchor.click();
    document.body.removeChild(anchor);
    setTimeout(function () {
      URL.revokeObjectURL(url);
    }, 1000);
  }
});
