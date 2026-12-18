# Run this from the repository root after the rendering regression tests, to update the reference images.
# It copies only the images of samples whose test failed or had no reference image yet. A passing test
# never overwrites its reference image, even when the new image differs slightly, because every
# rewritten image stays in the Git history forever.
# Check the generated images before running this. Also search the documentation for: rendering tests

$changedFolder = ".\Tests\Mapsui.Rendering.Skia.Tests\bin\Debug\net9.0\Resources\Images\ChangedRegression"
$originalFolder = ".\Tests\Mapsui.Rendering.Skia.Tests\Resources\Images\OriginalRegression"

$images = @(Get-ChildItem -Path $changedFolder -Filter *.png -ErrorAction SilentlyContinue)
if ($images.Count -eq 0) {
    Write-Host "No failed or new images found in $changedFolder. Nothing to copy."
    return
}

foreach ($image in $images) {
    Copy-Item -Path $image.FullName -Destination $originalFolder -Force
    Write-Host "Updated $($image.Name)"
}

# Clear the folder so that a later run does not copy the same images again.
$images | Remove-Item
Write-Host "$($images.Count) reference image(s) updated. Check git status before committing."
