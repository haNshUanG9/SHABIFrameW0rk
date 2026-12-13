using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEngine;

public static class DocxSaver
{
    public static bool SaveAsDocx(string content, string fileName = "document.docx")
    {
        try
        {
            string outputPath = Path.Combine(Application.persistentDataPath, fileName);
            
            // XML特殊字符转义
            string escapedContent = EscapeXml(content);

            // 生成各个XML文件内容
            string documentXml = GenerateDocumentXml(escapedContent);
            string relsRels = GenerateRelsRels();
            string contentTypes = GenerateContentTypes();
            string coreXml = GenerateCoreXml();
            string appXml = GenerateAppXml();

            // 创建ZIP压缩包（.docx）
            using (FileStream fs = new FileStream(outputPath, FileMode.Create))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                AddFileToZip(zip, "_rels/.rels", relsRels);
                AddFileToZip(zip, "word/document.xml", documentXml);
                AddFileToZip(zip, "[Content_Types].xml", contentTypes);
                AddFileToZip(zip, "docProps/core.xml", coreXml);
                AddFileToZip(zip, "docProps/app.xml", appXml);
            }

            Debug.Log($"文件保存成功：{outputPath}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"保存失败: {e}");
            return false;
        }
    }
    public static bool SaveAsDocx(List<string> contents, string fileName = "document.docx")
    {
        try
        {
            string outputPath = Path.Combine(Application.persistentDataPath, fileName);
            
            // 转义所有内容项
            var escapedContents = contents.Select(EscapeXml).ToList();

            // 生成各个XML文件内容
            string documentXml = GenerateMultiParagraphDocumentXml(escapedContents);
            string relsRels = GenerateRelsRels();
            string contentTypes = GenerateContentTypes();
            string coreXml = GenerateCoreXml();
            string appXml = GenerateAppXml();

            // 创建ZIP压缩包（.docx）
            using (FileStream fs = new FileStream(outputPath, FileMode.Create))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                AddFileToZip(zip, "_rels/.rels", relsRels);
                AddFileToZip(zip, "word/document.xml", documentXml);
                AddFileToZip(zip, "[Content_Types].xml", contentTypes);
                AddFileToZip(zip, "docProps/core.xml", coreXml);
                AddFileToZip(zip, "docProps/app.xml", appXml);
            }

            Debug.Log($"文件保存成功：{outputPath}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"保存失败: {e}");
            return false;
        }
    }

    private static string GenerateMultiParagraphDocumentXml(List<string> contents)
    {
        var paragraphs = new StringBuilder();
        
        foreach (var content in contents)
        {
            paragraphs.AppendLine($@"
    <w:p>
      <w:r>
        <w:t>{content}</w:t>
      </w:r>
    </w:p>");
        }

        return $@"<?xml version='1.0' encoding='UTF-8' standalone='yes'?>
<w:document xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'>
  <w:body>
    {paragraphs}
    <w:sectPr>
      <w:pgSz w:w='12240' w:h='15840'/>
      <w:pgMar w:top='1440' w:right='1440' w:bottom='1440' w:left='1440' 
               w:header='720' w:footer='720' w:gutter='0'/>
      <w:cols w:space='720'/>
      <w:docGrid w:linePitch='360'/>
    </w:sectPr>
  </w:body>
</w:document>";
    }

    private static string EscapeXml(string content)
    {
        return content
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&apos;");
    }

    private static void AddFileToZip(ZipArchive zip, string entryName, string content)
    {
        var entry = zip.CreateEntry(entryName);
        using (StreamWriter writer = new StreamWriter(entry.Open()))
        {
            writer.Write(content);
        }
    }

    private static string GenerateDocumentXml(string content)
    {
        return $@"<?xml version='1.0' encoding='UTF-8' standalone='yes'?>
<w:document xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'>
  <w:body>
    <w:p>
      <w:r>
        <w:t>{content}</w:t>
      </w:r>
    </w:p>
    <w:sectPr>
      <w:pgSz w:w='12240' w:h='15840'/>
      <w:pgMar w:top='1440' w:right='1440' w:bottom='1440' w:left='1440' 
               w:header='720' w:footer='720' w:gutter='0'/>
      <w:cols w:space='720'/>
      <w:docGrid w:linePitch='360'/>
    </w:sectPr>
  </w:body>
</w:document>";
    }

    private static string GenerateRelsRels()
    {
        return @"<?xml version='1.0' encoding='UTF-8' standalone='yes'?>
<Relationships xmlns='http://schemas.openxmlformats.org/package/2006/relationships'>
  <Relationship Id='rId1' 
    Type='http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument' 
    Target='word/document.xml'/>
</Relationships>";
    }

    private static string GenerateContentTypes()
    {
        return @"<?xml version='1.0' encoding='UTF-8' standalone='yes'?>
<Types xmlns='http://schemas.openxmlformats.org/package/2006/content-types'>
  <Default Extension='rels' ContentType='application/vnd.openxmlformats-package.relationships+xml'/>
  <Default Extension='xml' ContentType='application/xml'/>
  <Override PartName='/word/document.xml' 
    ContentType='application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml'/>
</Types>";
    }

    private static string GenerateCoreXml()
    {
        string timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        return $@"<?xml version='1.0' encoding='UTF-8' standalone='yes'?>
<cp:coreProperties xmlns:cp='http://schemas.openxmlformats.org/package/2006/metadata/core-properties' 
  xmlns:dc='http://purl.org/dc/elements/1.1/' 
  xmlns:dcterms='http://purl.org/dc/terms/' 
  xmlns:xsi='http://www.w3.org/2001/XMLSchema-instance'>
  <dc:creator>Unity Generated</dc:creator>
  <cp:lastModifiedBy>Unity</cp:lastModifiedBy>
  <dcterms:created xsi:type='dcterms:W3CDTF'>{timestamp}</dcterms:created>
  <dcterms:modified xsi:type='dcterms:W3CDTF'>{timestamp}</dcterms:modified>
</cp:coreProperties>";
    }

    private static string GenerateAppXml()
    {
        return @"<?xml version='1.0' encoding='UTF-8' standalone='yes'?>
<Properties xmlns='http://schemas.openxmlformats.org/officeDocument/2006/extended-properties'>
  <Application>Unity Docx Generator</Application>
  <AppVersion>1.0</AppVersion>
</Properties>";
    }
}
