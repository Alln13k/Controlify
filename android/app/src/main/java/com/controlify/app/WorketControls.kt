package com.controlify.app

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp

/** Worket's 9px control radius and compact padding, with Android touch targets. */
@Composable
fun Button(onClick:()->Unit,modifier:Modifier=Modifier,enabled:Boolean=true,content:@Composable RowScope.()->Unit) {
    androidx.compose.material3.Button(onClick,modifier.heightIn(min=44.dp),enabled,shape=RoundedCornerShape(9.dp),contentPadding=PaddingValues(horizontal=16.dp,vertical=8.dp),content=content)
}
@Composable
fun TextButton(onClick:()->Unit,modifier:Modifier=Modifier,enabled:Boolean=true,content:@Composable RowScope.()->Unit) {
    androidx.compose.material3.TextButton(onClick,modifier.heightIn(min=44.dp),enabled,shape=RoundedCornerShape(9.dp),colors=ButtonDefaults.textButtonColors(contentColor=Studio.Ink),contentPadding=PaddingValues(horizontal=12.dp,vertical=6.dp),content=content)
}
@Composable
fun OutlinedButton(onClick:()->Unit,modifier:Modifier=Modifier,enabled:Boolean=true,content:@Composable RowScope.()->Unit) {
    androidx.compose.material3.OutlinedButton(onClick,modifier.heightIn(min=44.dp),enabled,shape=RoundedCornerShape(9.dp),border=BorderStroke(1.dp,Studio.Border),colors=ButtonDefaults.outlinedButtonColors(contentColor=Studio.Ink),content=content)
}
@Composable
fun FilterChip(selected:Boolean,onClick:()->Unit,label:@Composable ()->Unit,modifier:Modifier=Modifier,enabled:Boolean=true) {
    androidx.compose.material3.FilterChip(selected,onClick,label,modifier.heightIn(min=44.dp),enabled=enabled,shape=RoundedCornerShape(9.dp),colors=FilterChipDefaults.filterChipColors(containerColor=Studio.Surface.copy(alpha=.6f),labelColor=Studio.Muted,selectedContainerColor=Studio.Accent.copy(alpha=.14f),selectedLabelColor=Studio.Ink))
}
