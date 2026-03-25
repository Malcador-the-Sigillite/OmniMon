# OmniMon

## Description
**OmniMon** is a tool for monitoring servers and their reachability. It allows configuration of hosts, ports, and protocols to be checked and can provide results in various formats, including Prometheus.

## Quick Start
### Build
```sh
dotnet build
```

### Release Build - Cross Compile
```sh
dotnet build -c Release -p:TargetArch=linux-x64 --self-contained
```

### Run - Prometheus output
```sh
.\OmniMon.exe -s -c .\foo\bar\config.json -o prometheus
```

## Installation
Download the latest version of **OmniMon** and ensure that all required dependencies are installed. The application can be started directly from the command line.

## Usage
-s, --server Starts server mode.
-h, --host Sets the server host. 
-p, --port Sets the server port. 
-r, --protocol (Default: HTTP) Sets the protocol to test. 
-c, --config Path to the JSON configuration file. 
-o, --output (Default: CLI) Choose output format (CLI or Prometheus). 
-e, --explain-config (Default: false) Explains the content and format of the configuration file. 
--help Shows help. 
--version Shows version information.

## Example Configuration
Configuration is done via a JSON file that should have the following structure:

```json
{
  "MonitoredServers": [
    {
      "Host": "www.sample1.com",
      "Port": 40,
      "Protocol": "HTTP",
      "Interval": 60,
      "System": "Sample",
      "Note": "",
      "Environment": "Dev",
      "Type": "Website"
    }
  ],
  "ApplicationServer": {
    "Host": "localhost",
    "Port": "8080"
  }
}
```

## Explanation of Configuration Fields
### MonitoredServers
Host: Hostname of the target to check.

**Port**: Port to check.
> Default Ports:  
> 80 : HTTP  
> 443 : HTTPS  
> 445 : SMB  
> 1433 : MSSQL Server  
> 3389 : RDP  

**Protocol**: Protocol to test (HTTP, TCP, ICMP). Default: HTTP
**Interval** *(optional)*: Seconds between checks. Only used when -s or --server is enabled.
**System** *(optional)*: Associated system.
**Note** *(optional)*: Additional information or notes.
**Environment** *(optional)*: Server environment.
**Type** *(optional)*: Purpose of the server (e.g., Website, Database).

## ApplicationServer
**Host**: Hostname of the application server (e.g., for Prometheus).
**Port**: Port of the application server.
