/**
 * Starts a .NET app and returns its exported methods.
 *
 * @param script The address of its dotnet.js within the site, with a version that keeps the browser from taking the file of
 * an earlier deployment out of its cache.
 * @param showProgress Gets the size of what has arrived so far, such as "3.1 MB".
 */
export async function startDotnet(script: string, showProgress: (size: string) => void) {
    let received = 0

    // Loads the large files, to say how far the download is. Returning undefined leaves a file to .NET.
    function download(type: string, _name: string, url: string, integrity: string) {
        return type === 'assembly' || type === 'dotnetwasm' ? fetch(url, { integrity }).then(countBytes) : undefined
    }

    function countBytes(response: Response) {
        if (!response.ok || !response.body) {
            return response
        }

        const counter = new TransformStream<Uint8Array<ArrayBuffer>, Uint8Array<ArrayBuffer>>({
            transform(chunk, controller) {
                received += chunk.byteLength
                showProgress(`${(received / 1e6).toFixed(1)} MB`)
                controller.enqueue(chunk)
            },
        })
        return new Response(response.body.pipeThrough(counter), response)
    }

    const { dotnet } = await import(/* @vite-ignore */ `${import.meta.env.BASE_URL.replace(/\/$/, '')}/${script}`)
    const { getAssemblyExports, getConfig, runMain } = await dotnet.withResourceLoader(download).create()
    const assembly = getConfig().mainAssemblyName
    await runMain(assembly)
    return getAssemblyExports(assembly)
}
