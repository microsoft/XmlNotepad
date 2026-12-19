<?xml version="1.0" ?>
<x:stylesheet xmlns:x="http://www.w3.org/1999/XSL/Transform" version="1.0"
              xmlns:dt="http://www.w3.org/2001/XMLSchema-instance"
              xmlns:d2="urn:schemas-microsoft-com:datatypes">
	<x:output method="html"/>
	<x:template match="/">
		<HTML>
			<HEAD>
				<STYLE>
          <![CDATA[
    body {font-family:$FONT_FAMILY;font-size:$FONT_SIZE;margin-right:1.5em;background:$BACKGROUND_COLOR;color: $TEXT_COLOR;}
		table {
			width: 100%;
			border-collapse: collapse;
	  }
		thead {
			background-color: $ELEMENT_COLOR;
			color: $BACKGROUND_COLOR;
		}
		th, td {
			border: 1px solid #ddd;
			padding: 4px 4px;
			text-align: left;
		}
		th {
			font-weight: bold;
		}
		tr:nth-child(even) {
			background-color: $CONTAINER_BACKGROUND_COLOR;
		}
		td.attr {
		  padding-left: 2em;
		}
    ]]>
				</STYLE>
			</HEAD>
			<BODY class="st">
				<x:apply-templates />
			</BODY>
		</HTML>
	</x:template>
	<!-- try and pretty print xml declaration attributes, if xslt will match it -->
	<x:template match="XmlStatsReport">
		<x:apply-templates />
	</x:template>
	
	<x:template match="XmlStats">
		<h2>
			XmlStats version <x:value-of select="@version"/> by <x:value-of select="@authors"/>
	  </h2>		
	</x:template>
	
	<x:template match="file">
		<p>
			<x:value-of select="@path"/> processed in <x:value-of select="@elapsed"/> ms.
		</p>
	</x:template>

	<x:template match="summary">
		<h3>Summary</h3>
		<x:apply-templates select="elements"/>
		<table>
			<thead>
				<tr>
					<th>name</th>
					<th>count</th>
					<th>chars</th>
				</tr>
			</thead>
			<tbody>
				<x:apply-templates select="element"/>
			</tbody>
		</table>
	</x:template>

	<x:template match="elements">
		<p>
			Found <x:value-of select="@unique"/> unique elements, and a total of <x:value-of select="@total"/> nodes and <x:value-of select="@chars"/> text characters.
		</p>
	</x:template>

	<x:template match="element">
		<tr>
			<td>
				<x:value-of select="@name"/>
			</td>
			<td>
				<x:value-of select="@count"/>
			</td>
			<td><x:value-of select="@chars"/></td>
		</tr>
		<x:apply-templates select="attributes"/>
	</x:template>

	<x:template match="attribute">
		<tr>
			<td class="attr">
				@<x:value-of select="@name"/>
			</td>
			<td>
				<x:value-of select="@count"/>
			</td>
			<td>
				<x:value-of select="@chars"/>
			</td>
		</tr>
		<x:apply-templates select="attributes"/>
	</x:template>
	<x:template match="help">
		<hr/>
		<x:apply-templates />
	</x:template>
	
	<x:template match="line">
		<p><x:value-of select="."/></p>
	</x:template>

</x:stylesheet>
