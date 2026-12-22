# Publishing metadata snapshots

A deployment of a workload whose screens the TALXIS host draws uploads the files of a
[metadata snapshot](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#metadata-snapshot) to
static storage, such as a CDN. The
[frontend](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#frontend) and other programs load it
from there.

A workload that runs on Dataverse with Power Apps needs none. Unified Interface reads metadata from its environment.

## How it works

The kernel writes the files of a metadata snapshot, the same for a disk and for static storage
([MS-6](https://github.com/TALXIS/metadata/blob/master/docs/design/formats/metadata-snapshots.md#ms-6)). Uploading them
and telling which
[metadata version](https://github.com/TALXIS/metadata/blob/master/docs/platform/glossary.md#metadata-version) an
environment runs belong to the deployment. Caching and deciding who may read them belong to the host that serves the
files, which the deployment chooses ([PMS-2](#pms-2)).

## Rules

- <a id="pms-1"></a>PMS-1 DO NOT change an uploaded file of a metadata version. Switch an environment by changing only
  the file that names its metadata version
  ([MS-8](https://github.com/TALXIS/metadata/blob/master/docs/design/formats/metadata-snapshots.md#ms-8))
- <a id="pms-2"></a>PMS-2 DO NOT upload a metadata snapshot where a caller can read it who may not read that
  environment's metadata. Entity names, attributes and forms describe a customer's business

## Related

- [Metadata snapshots](https://github.com/TALXIS/metadata/blob/master/docs/design/formats/metadata-snapshots.md): the
  files, and the two ways to load them
- [Metadata provider](https://github.com/TALXIS/frontend/blob/master/docs/design/data/metadata-provider.md): how the
  frontend reads metadata
- [Deploying solutions and PD packages](deploying-solutions-and-pd-packages.md): the deployment of the workload itself
